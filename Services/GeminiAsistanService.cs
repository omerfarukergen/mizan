using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Mizan.Data;
using Mizan.Models;
using Mizan.Models.ViewModels;

namespace Mizan.Services
{
    /// <summary>
    /// Google Gemini REST API tabanlı doğal dil Spotlight asistan servisi.
    /// API anahtarı boşsa, kota/ağ/yetki/zaman aşımı veya parse hatası oluşursa
    /// kesintisiz biçimde YerelAsistanService'e (fallback) düşer.
    /// </summary>
    public class GeminiAsistanService : IAsistanService
    {
        private readonly GeminiSettings _settings;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly MizanDbContext _context;
        private readonly YerelAsistanService _yerelFallback;
        private readonly IAsistanSorguService _sorguService;
        private readonly ILogger<GeminiAsistanService> _logger;

        private static readonly CultureInfo TrCulture = new("tr-TR");
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString
        };

        private static readonly HashSet<string> GecerliTurler = new(StringComparer.OrdinalIgnoreCase)
        {
            "Harcama", "Gelir", "Gorev", "Not", "Aliskanlik", "GelenKutusu"
        };

        public GeminiAsistanService(
            IOptions<GeminiSettings> settings,
            IHttpClientFactory httpClientFactory,
            MizanDbContext context,
            YerelAsistanService yerelFallback,
            IAsistanSorguService sorguService,
            ILogger<GeminiAsistanService> logger)
        {
            _settings = settings.Value;
            _httpClientFactory = httpClientFactory;
            _context = context;
            _yerelFallback = yerelFallback;
            _sorguService = sorguService;
            _logger = logger;
        }

        public async Task<AsistanYanitDto> MesajAnalizEtAsync(string mesaj, int? kullaniciId = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(mesaj))
            {
                return await _yerelFallback.MesajAnalizEtAsync(mesaj, kullaniciId, cancellationToken);
            }

            if (string.IsNullOrWhiteSpace(_settings.ApiKey))
            {
                _logger.LogInformation("GeminiSettings:ApiKey boş; yerel yedek asistana geçildi.");
                return await FallbackAsync(mesaj, kullaniciId, "Gemini API anahtarı tanımlı değil", cancellationToken);
            }

            var kategoriler = await _context.Kategoriler
                .AsNoTracking()
                .Where(k => k.Durum == 1 && (k.KullaniciId == null || (kullaniciId.HasValue && k.KullaniciId == kullaniciId.Value)))
                .OrderBy(k => k.Tur)
                .ThenBy(k => k.KategoriAdi)
                .Select(k => new KategoriBaglam(k.Id, k.KategoriAdi, k.Tur, k.Ikon ?? "🏷️"))
                .ToListAsync(cancellationToken);

            var modelAdi = string.IsNullOrWhiteSpace(_settings.Model) ? "gemini-3.5-flash-lite" : _settings.Model.Trim();
            var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(modelAdi)}:generateContent";
            var timeoutSec = Math.Clamp(_settings.TimeoutSeconds, 3, 60);

            var systemPrompt = SystemPromptOlustur(kategoriler);
            var payload = IstekGovdesiOlustur(systemPrompt, mesaj.Trim());

            try
            {
                var client = _httpClientFactory.CreateClient("GeminiApi");
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(TimeSpan.FromSeconds(timeoutSec));

                using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
                request.Headers.Add("x-goog-api-key", _settings.ApiKey.Trim());
                request.Content = new StringContent(
                    JsonSerializer.Serialize(payload),
                    Encoding.UTF8,
                    "application/json");

                using var response = await client.SendAsync(request, cts.Token);
                var rawBody = await response.Content.ReadAsStringAsync(cts.Token);

                if (!response.IsSuccessStatusCode)
                {
                    var kisaltilmisGovde = rawBody.Length > 600 ? rawBody[..600] : rawBody;
                    _logger.LogWarning(
                        "Gemini API başarısız yanıt döndü. HTTP {StatusCode}. Gövde: {ResponseBody}",
                        (int)response.StatusCode, kisaltilmisGovde);

                    var neden = response.StatusCode switch
                    {
                        HttpStatusCode.TooManyRequests => "Gemini API kota/istek sınırı aşıldı (HTTP 429)",
                        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => $"Gemini API yetkilendirme hatası (HTTP {(int)response.StatusCode})",
                        HttpStatusCode.NotFound => $"Gemini model bulunamadı ({modelAdi}, HTTP 404)",
                        _ => $"Gemini API hatası (HTTP {(int)response.StatusCode})"
                    };

                    return await FallbackAsync(mesaj, kullaniciId, neden, cancellationToken);
                }

                var parsed = GeminiYanitiniCozumle(rawBody, kategoriler);
                if (parsed == null)
                {
                    _logger.LogWarning("Gemini API JSON yanıtı ayrıştırılamadı. Ham gövde: {Body}", rawBody.Length > 600 ? rawBody[..600] : rawBody);
                    return await FallbackAsync(mesaj, kullaniciId, "Gemini yanıt formatı ayrıştırılamadı", cancellationToken);
                }

                // Okuma / Sorgu niyeti ise gerçek verileri EF Core LINQ üzerinden çek
                if (string.Equals(parsed.NiyetTipi, "Sorgu", StringComparison.OrdinalIgnoreCase) &&
                    parsed.SorguParam != null &&
                    kullaniciId.HasValue)
                {
                    var sorguYanit = await _sorguService.SorgulaAsync(kullaniciId.Value, parsed.SorguParam, cancellationToken);
                    parsed.NiyetTipi = "Sorgu";
                    parsed.SorguYanit = sorguYanit;
                    parsed.YanitMetni = sorguYanit.OzetMetin;
                    parsed.Islemler.Clear();
                }

                return parsed;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning("Gemini API isteği {Timeout} saniye içinde yanıt vermedi (zaman aşımı).", timeoutSec);
                return await FallbackAsync(mesaj, kullaniciId, $"Gemini API zaman aşımı ({timeoutSec} sn)", cancellationToken);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogWarning(ex, "Gemini API ağ bağlantı hatası oluştu.");
                return await FallbackAsync(mesaj, kullaniciId, "Gemini API ağ bağlantı hatası", cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GeminiAsistanService içinde beklenmeyen hata oluştu.");
                return await FallbackAsync(mesaj, kullaniciId, "Gemini servisinde beklenmeyen hata", cancellationToken);
            }
        }

        private async Task<AsistanYanitDto> FallbackAsync(string mesaj, int? kullaniciId, string neden, CancellationToken cancellationToken)
        {
            var sonuc = await _yerelFallback.MesajAnalizEtAsync(mesaj, kullaniciId, cancellationToken);
            sonuc.Kaynak = "Yerel";
            sonuc.FallbackNedeni = neden;
            return sonuc;
        }

        private static string SystemPromptOlustur(List<KategoriBaglam> kategoriler)
        {
            var simdiMetin = DateTime.Now.ToString("yyyy-MM-dd HH:mm dddd", TrCulture);
            var sb = new StringBuilder();

            sb.AppendLine("Sen 'Mizan' kişisel ajanda, finans, not ve odak uygulamasının sade, samimi ve pratik Türkçe asistanısın.");
            sb.AppendLine($"Şu anki tam yerel tarih ve saat: {simdiMetin}.");
            sb.AppendLine("Kurallar:");
            sb.AppendLine("0. ÖNCE niyeti sınıflandır: NiyetTipi='Sorgu' (kullanıcı kendi verisini soruyorsa: ör. 'bu ay yeme-içmeye ne kadar harcadım?', 'yarınki görevlerim ne?', 'gelirim ve net bakiyem ne?', 'notlarımda ... ara', 'alışkanlık durumum', 'son 7 gün en önemli radar haberleri ne?') VEYA NiyetTipi='Islem' (yeni kayıt ekleme veya sohbet/odak desteği).");
            sb.AppendLine("0b. NiyetTipi='Sorgu' ise ASLA rakam uydurma ve ASLA SQL üretme! Islemler dizisini boş ([]) bırak ve yalnızca SorguParam alanını doldur: SorguTipi ('HarcamaToplam'|'GelirToplam'|'Bakiye'|'GorevListe'|'NotAra'|'AliskanlikDurum'|'RadarOzet'), TarihBaslangic ('yyyy-MM-dd'), TarihBitis ('yyyy-MM-dd'), eşleşiyorsa KategoriId (aşağıdaki listeden) ve varsa AnahtarKelime.");
            sb.AppendLine("1. NiyetTipi='Islem' ise kullanıcının serbest Türkçe cümlesinde geçen TÜM eylemleri (tek cümlede birden fazla olabilir) tespit edip 'Islemler' dizisine ayır ve SorguParam=null bırak.");
            sb.AppendLine("2. Her işlem için uygun Tur seç: Harcama (gider), Gelir, Gorev, Not, Aliskanlik veya GelenKutusu.");
            sb.AppendLine("3. 'bugün', 'yarın', 'öbür gün', 'haftaya', 'pazartesi/salı/çarşamba/perşembe/cuma/cumartesi/pazar' gibi tüm göreceli tarihleri yukarıdaki tarihe göre mutlaka kesin 'yyyy-MM-dd' formatında Tarih alanına yaz.");
            sb.AppendLine("4. Kullanıcı saat belirtirse (ör. 'yarın 14:00', 'sabah 9'da', 'akşam 8'de', '16.30') Saat alanını 'HH:mm' (ör. '14:00', '09:00', '20:00') ve HatirlatmaZamani alanını 'yyyy-MM-ddTHH:mm' olarak doldur.");
            sb.AppendLine("5. Kullanıcı görev (Tur='Gorev') için gün/tarih belirtip SAAT belirtmezse (ör. 'yarın ziraat bankasına git diye görev koy'), Saat='09:00', HatirlatmaZamani='{Tarih}T09:00' olarak ayarla ve EmailHatirlatmaAktif=true döndür.");
            sb.AppendLine("6. 'diye görev koy', 'görev ekle', 'hatırlat', 'git', 'yap', 'al' gibi kalıplardan temiz ve düzgün Türkçe bir görev başlığı çıkar (ör. 'yarın ziraat bankasına git diye görev koy' -> Baslik: \"Ziraat Bankası'na git\").");
            sb.AppendLine("7. Tekrar eden finans ifadelerini yakala (ör. 'her ayın 5'i 12000 kira' -> TekrarEdenMi: true, Periyot: 'Aylik', Tarih: bu ayın 5'i).");
            sb.AppendLine("8. Sadece aşağıdaki listeden geçerli bir KategoriId seç; eşleşme yoksa KategoriId null bırak. İkon için tek bir uygun emoji öner.");
            sb.AppendLine("9. Kullanıcı dikkat dağınıklığı, stres veya yorgunluk belirtiyorsa 'YanitMetni' içinde 1-2 cümlelik sakin, 15 dakikalık küçük bir adıma yönlendiren samimi bir cevap yaz; kayıt çıkardıysan kısa bir onay cümlesi ver.");
            sb.AppendLine();
            sb.AppendLine("Aktif Kullanıcının Mevcut Kategorileri (Id | Ad | Tür | İkon):");

            foreach (var k in kategoriler)
            {
                sb.AppendLine($"- {k.Id} | {k.Ad} | {k.Tur} | {k.Ikon}");
            }

            return sb.ToString();
        }

        private static object IstekGovdesiOlustur(string systemPrompt, string kullaniciMesaji)
        {
            // generationConfig içinde yalnızca responseMimeType ve responseSchema gönderilir
            // (temperature, topP, topK, frequencyPenalty, presencePenalty gönderilmez).
            return new
            {
                system_instruction = new
                {
                    parts = new[] { new { text = systemPrompt } }
                },
                contents = new[]
                {
                    new
                    {
                        role = "user",
                        parts = new[] { new { text = kullaniciMesaji } }
                    }
                },
                generationConfig = new
                {
                    responseMimeType = "application/json",
                    responseSchema = new
                    {
                        type = "OBJECT",
                        properties = new
                        {
                            NiyetTipi = new
                            {
                                type = "STRING",
                                @enum = new[] { "Islem", "Sorgu" }
                            },
                            YanitMetni = new { type = "STRING" },
                            SorguParam = new
                            {
                                type = "OBJECT",
                                nullable = true,
                                properties = new
                                {
                                    SorguTipi = new
                                    {
                                        type = "STRING",
                                        @enum = new[] { "HarcamaToplam", "GelirToplam", "Bakiye", "GorevListe", "NotAra", "AliskanlikDurum", "RadarOzet" }
                                    },
                                    TarihBaslangic = new { type = "STRING", nullable = true },
                                    TarihBitis = new { type = "STRING", nullable = true },
                                    KategoriId = new { type = "INTEGER", nullable = true },
                                    AnahtarKelime = new { type = "STRING", nullable = true }
                                },
                                required = new[] { "SorguTipi" }
                            },
                            Islemler = new
                            {
                                type = "ARRAY",
                                items = new
                                {
                                    type = "OBJECT",
                                    properties = new
                                    {
                                        Tur = new
                                        {
                                            type = "STRING",
                                            @enum = new[] { "Harcama", "Gelir", "Gorev", "Not", "Aliskanlik", "GelenKutusu" }
                                        },
                                        Baslik = new { type = "STRING" },
                                        Tutar = new { type = "NUMBER", nullable = true },
                                        KategoriId = new { type = "INTEGER", nullable = true },
                                        Ikon = new { type = "STRING", nullable = true },
                                        Tarih = new { type = "STRING", nullable = true },
                                        Saat = new { type = "STRING", nullable = true },
                                        HatirlatmaZamani = new { type = "STRING", nullable = true },
                                        EmailHatirlatmaAktif = new { type = "BOOLEAN", nullable = true },
                                        Oncelik = new
                                        {
                                            type = "STRING",
                                            nullable = true,
                                            @enum = new[] { "Dusuk", "Orta", "Yuksek" }
                                        },
                                        NotIcerigi = new { type = "STRING", nullable = true },
                                        TekrarEdenMi = new { type = "BOOLEAN", nullable = true },
                                        Periyot = new
                                        {
                                            type = "STRING",
                                            nullable = true,
                                            @enum = new[] { "Aylik", "Haftalik", "Yillik" }
                                        },
                                        KisaAciklama = new { type = "STRING" }
                                    },
                                    required = new[] { "Tur", "Baslik", "KisaAciklama" }
                                }
                            }
                        },
                        required = new[] { "NiyetTipi", "YanitMetni", "Islemler" }
                    }
                }
            };
        }

        private static AsistanYanitDto? GeminiYanitiniCozumle(string rawBody, List<KategoriBaglam> kategoriler)
        {
            using var doc = JsonDocument.Parse(rawBody);
            if (!doc.RootElement.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0)
                return null;

            var first = candidates[0];
            if (!first.TryGetProperty("content", out var content) ||
                !content.TryGetProperty("parts", out var parts) ||
                parts.GetArrayLength() == 0)
                return null;

            var jsonText = parts[0].GetProperty("text").GetString();
            if (string.IsNullOrWhiteSpace(jsonText))
                return null;

            jsonText = jsonText.Trim();
            if (jsonText.StartsWith("```"))
            {
                var firstNewLine = jsonText.IndexOf('\n');
                if (firstNewLine > 0) jsonText = jsonText[(firstNewLine + 1)..];
                if (jsonText.EndsWith("```")) jsonText = jsonText[..^3];
                jsonText = jsonText.Trim();
            }

            var model = JsonSerializer.Deserialize<GeminiJsonResponse>(jsonText, JsonOptions);
            if (model == null) return null;

            var katMap = kategoriler.ToDictionary(k => k.Id);
            var niyet = string.Equals(model.NiyetTipi, "Sorgu", StringComparison.OrdinalIgnoreCase) && model.SorguParam != null
                ? "Sorgu"
                : "Islem";

            var sonuc = new AsistanYanitDto
            {
                NiyetTipi = niyet,
                YanitMetni = string.IsNullOrWhiteSpace(model.YanitMetni)
                    ? "Kayıtlarını hazırladım, onaylayıp ekleyebilirsin."
                    : model.YanitMetni.Trim(),
                Kaynak = "AI"
            };

            if (niyet == "Sorgu" && model.SorguParam != null)
            {
                int? validKatId = model.SorguParam.KategoriId.HasValue && katMap.ContainsKey(model.SorguParam.KategoriId.Value)
                    ? model.SorguParam.KategoriId.Value
                    : null;

                sonuc.SorguParam = new AsistanSorguParamDto
                {
                    SorguTipi = string.IsNullOrWhiteSpace(model.SorguParam.SorguTipi) ? "Bakiye" : model.SorguParam.SorguTipi.Trim(),
                    TarihBaslangic = string.IsNullOrWhiteSpace(model.SorguParam.TarihBaslangic) ? null : model.SorguParam.TarihBaslangic.Trim(),
                    TarihBitis = string.IsNullOrWhiteSpace(model.SorguParam.TarihBitis) ? null : model.SorguParam.TarihBitis.Trim(),
                    KategoriId = validKatId,
                    AnahtarKelime = string.IsNullOrWhiteSpace(model.SorguParam.AnahtarKelime) ? null : model.SorguParam.AnahtarKelime.Trim()
                };
                return sonuc;
            }

            if (model.Islemler != null)
            {
                foreach (var item in model.Islemler)
                {
                    if (string.IsNullOrWhiteSpace(item.Baslik)) continue;

                    var tur = NormalizeTur(item.Tur);
                    int? gecerliKatId = null;
                    string? katAdi = null;
                    string? katIkon = null;

                    if (item.KategoriId.HasValue && katMap.TryGetValue(item.KategoriId.Value, out var bulunanKat))
                    {
                        bool turUyumlu =
                            (tur == "Harcama" && bulunanKat.Tur == "Harcama") ||
                            (tur == "Gelir" && bulunanKat.Tur == "Gelir") ||
                            (tur == "Gorev" && bulunanKat.Tur == "Gorev") ||
                            (tur == "Not" && bulunanKat.Tur == "Not");

                        if (turUyumlu)
                        {
                            gecerliKatId = bulunanKat.Id;
                            katAdi = bulunanKat.Ad;
                            katIkon = bulunanKat.Ikon;
                        }
                    }

                    DateTime? parsedTarih = null;
                    if (!string.IsNullOrWhiteSpace(item.Tarih) &&
                        DateTime.TryParseExact(item.Tarih.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                    {
                        parsedTarih = dt.Date;
                    }

                    var gecerliTarihStr = (parsedTarih ?? DateTime.Today).ToString("yyyy-MM-dd");

                    // Saat & Hatırlatma Zamanı normalizasyonu
                    string? saatStr = NormalizeSaat(item.Saat);
                    string? hatirlatmaStr = NormalizeHatirlatmaZamani(item.HatirlatmaZamani);

                    if (tur == "Gorev")
                    {
                        if (string.IsNullOrWhiteSpace(hatirlatmaStr))
                        {
                            var varsayilanSaat = saatStr ?? "09:00";
                            hatirlatmaStr = $"{gecerliTarihStr}T{varsayilanSaat}";
                            saatStr = varsayilanSaat;
                        }
                        else if (string.IsNullOrWhiteSpace(saatStr) && hatirlatmaStr.Length >= 16)
                        {
                            saatStr = hatirlatmaStr.Substring(11, 5);
                        }
                    }

                    var oncelik = item.Oncelik is "Dusuk" or "Orta" or "Yuksek" ? item.Oncelik : null;
                    var periyot = item.Periyot is "Aylik" or "Haftalik" or "Yillik" ? item.Periyot : null;
                    var ikon = IkonEslestirmeHelper.EslestirVeyaVarsayilan(item.Ikon, item.Baslik, katIkon);

                    sonuc.Islemler.Add(new AsistanIslemDto
                    {
                        Tur = tur,
                        Baslik = item.Baslik.Trim(),
                        Tutar = item.Tutar.HasValue && item.Tutar.Value > 0 ? Math.Round(item.Tutar.Value, 2) : null,
                        KategoriId = gecerliKatId,
                        KategoriAdi = katAdi,
                        Ikon = ikon,
                        Tarih = gecerliTarihStr,
                        Saat = saatStr,
                        HatirlatmaZamani = hatirlatmaStr,
                        EmailHatirlatmaAktif = tur == "Gorev" ? (item.EmailHatirlatmaAktif ?? true) : false,
                        Oncelik = oncelik ?? (tur == "Gorev" ? "Orta" : null),
                        NotIcerigi = string.IsNullOrWhiteSpace(item.NotIcerigi) ? null : item.NotIcerigi.Trim(),
                        TekrarEdenMi = item.TekrarEdenMi == true,
                        Periyot = item.TekrarEdenMi == true ? (periyot ?? "Aylik") : null,
                        KisaAciklama = string.IsNullOrWhiteSpace(item.KisaAciklama)
                            ? $"{tur}{(katAdi != null ? $" · {katAdi}" : "")}"
                            : item.KisaAciklama.Trim()
                    });
                }
            }

            return sonuc;
        }

        private static string? NormalizeSaat(string? saat)
        {
            if (string.IsNullOrWhiteSpace(saat)) return null;
            var temiz = saat.Trim().Replace('.', ':');
            if (TimeSpan.TryParseExact(temiz, @"hh\:mm", CultureInfo.InvariantCulture, out var ts) ||
                TimeSpan.TryParseExact(temiz, @"h\:mm", CultureInfo.InvariantCulture, out ts))
            {
                return $"{ts.Hours:00}:{ts.Minutes:00}";
            }
            return null;
        }

        private static string? NormalizeHatirlatmaZamani(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            if (DateTime.TryParse(raw.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var dt) ||
                DateTime.TryParse(raw.Trim(), TrCulture, DateTimeStyles.AssumeLocal, out dt))
            {
                return dt.ToString("yyyy-MM-ddTHH:mm");
            }
            return null;
        }

        private static string NormalizeTur(string? tur)
        {
            if (string.IsNullOrWhiteSpace(tur)) return "Gorev";
            foreach (var g in GecerliTurler)
            {
                if (string.Equals(g, tur.Trim(), StringComparison.OrdinalIgnoreCase))
                    return g;
            }
            return "GelenKutusu";
        }

        private sealed record KategoriBaglam(int Id, string Ad, string Tur, string Ikon);

        private sealed class GeminiJsonResponse
        {
            public string? NiyetTipi { get; set; }
            public string? YanitMetni { get; set; }
            public GeminiRawSorguParam? SorguParam { get; set; }
            public List<GeminiRawIslem>? Islemler { get; set; }
        }

        private sealed class GeminiRawSorguParam
        {
            public string? SorguTipi { get; set; }
            public string? TarihBaslangic { get; set; }
            public string? TarihBitis { get; set; }
            public int? KategoriId { get; set; }
            public string? AnahtarKelime { get; set; }
        }

        private sealed class GeminiRawIslem
        {
            public string? Tur { get; set; }
            public string? Baslik { get; set; }
            public decimal? Tutar { get; set; }
            public int? KategoriId { get; set; }
            public string? Ikon { get; set; }
            public string? Tarih { get; set; }
            public string? Saat { get; set; }
            public string? HatirlatmaZamani { get; set; }
            public bool? EmailHatirlatmaAktif { get; set; }
            public string? Oncelik { get; set; }
            public string? NotIcerigi { get; set; }
            public bool? TekrarEdenMi { get; set; }
            public string? Periyot { get; set; }
            public string? KisaAciklama { get; set; }
        }
    }
}
