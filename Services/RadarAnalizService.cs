using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using Mizan.Models;
using Mizan.Models.ViewModels;

namespace Mizan.Services
{
    public class RadarAnalizService
    {
        private readonly GeminiSettings _geminiSettings;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<RadarAnalizService> _logger;

        private static readonly CultureInfo TrCulture = new("tr-TR");
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString
        };

        private static readonly HashSet<string> GecerliKategoriler = new(StringComparer.OrdinalIgnoreCase)
        {
            "Dunya", "Finans", "Egitim", "Sertifika", "Ozel"
        };

        public RadarAnalizService(
            IOptions<GeminiSettings> geminiSettings,
            IHttpClientFactory httpClientFactory,
            ILogger<RadarAnalizService> logger)
        {
            _geminiSettings = geminiSettings.Value;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task<(List<RadarOgesi> Ogeler, int AiSayisi, int YerelSayisi, string? FallbackNedeni)> AnalizEtAsync(
            int kullaniciId,
            List<HamRadarOgesiDto> hamOgeler,
            List<IlgiAlani> aktifIlgiAlanlari,
            CancellationToken cancellationToken = default)
        {
            if (hamOgeler == null || hamOgeler.Count == 0)
                return (new List<RadarOgesi>(), 0, 0, null);

            if (string.IsNullOrWhiteSpace(_geminiSettings.ApiKey))
            {
                _logger.LogInformation("Radar analizinde GeminiSettings:ApiKey boş; yerel puanlayıcı kullanılıyor.");
                var yerel = YerelTopluAnaliz(kullaniciId, hamOgeler, aktifIlgiAlanlari);
                return (yerel, 0, yerel.Count, "Gemini API anahtarı tanımlı değil");
            }

            var modelAdi = string.IsNullOrWhiteSpace(_geminiSettings.Model)
                ? "gemini-3.5-flash-lite"
                : _geminiSettings.Model.Trim();
            var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(modelAdi)}:generateContent";
            // Toplu 35 öğelik analiz için en az 20 saniye tanı
            var timeoutSec = Math.Clamp(Math.Max(_geminiSettings.TimeoutSeconds, 20), 10, 60);

            var systemPrompt = SystemPromptOlustur(aktifIlgiAlanlari);
            var userPrompt = KullaniciPromptOlustur(hamOgeler);
            var payload = IstekGovdesiOlustur(systemPrompt, userPrompt);

            try
            {
                var client = _httpClientFactory.CreateClient("GeminiApi");
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(TimeSpan.FromSeconds(timeoutSec));

                using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
                request.Headers.Add("x-goog-api-key", _geminiSettings.ApiKey.Trim());
                request.Content = new StringContent(
                    JsonSerializer.Serialize(payload),
                    Encoding.UTF8,
                    "application/json");

                using var response = await client.SendAsync(request, cts.Token);
                var rawBody = await response.Content.ReadAsStringAsync(cts.Token);

                if (!response.IsSuccessStatusCode)
                {
                    var kisalt = rawBody.Length > 500 ? rawBody[..500] : rawBody;
                    _logger.LogWarning(
                        "Radar Gemini API başarısız yanıt döndü. HTTP {StatusCode}. Gövde: {Body}",
                        (int)response.StatusCode, kisalt);

                    var neden = response.StatusCode switch
                    {
                        HttpStatusCode.TooManyRequests => "Gemini API kota sınırı (HTTP 429)",
                        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => $"Gemini yetki hatası (HTTP {(int)response.StatusCode})",
                        _ => $"Gemini API hatası (HTTP {(int)response.StatusCode})"
                    };

                    var yerel = YerelTopluAnaliz(kullaniciId, hamOgeler, aktifIlgiAlanlari);
                    return (yerel, 0, yerel.Count, neden);
                }

                var aiOgeleri = GeminiYanitiniCozumle(rawBody);
                if (aiOgeleri == null || aiOgeleri.Count == 0)
                {
                    _logger.LogWarning("Radar Gemini JSON yanıtı çözümlenemedi; yerel puanlayıcıya geçildi.");
                    var yerel = YerelTopluAnaliz(kullaniciId, hamOgeler, aktifIlgiAlanlari);
                    return (yerel, 0, yerel.Count, "Gemini yanıt formatı ayrıştırılamadı");
                }

                var aiMap = aiOgeleri
                    .GroupBy(x => x.Index)
                    .ToDictionary(g => g.Key, g => g.First());

                var sonuc = new List<RadarOgesi>(hamOgeler.Count);
                int aiSayisi = 0;
                int yerelSayisi = 0;
                var simdi = DateTime.Now;

                foreach (var ham in hamOgeler)
                {
                    if (aiMap.TryGetValue(ham.SiraNo, out var ai))
                    {
                        var kategori = GecerliKategoriler.Contains(ai.Kategori ?? string.Empty)
                            ? KategoriNormalize(ai.Kategori!)
                            : ham.VarsayilanKategori;

                        DateTime? sonTarih = null;
                        if (!string.IsNullOrWhiteSpace(ai.SonTarihTahmini) &&
                            DateTime.TryParseExact(ai.SonTarihTahmini.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                        {
                            sonTarih = dt.Date;
                        }

                        var baslik = !string.IsNullOrWhiteSpace(ai.TurkceBaslik) ? ai.TurkceBaslik.Trim() : ham.Baslik;
                        var ozet = !string.IsNullOrWhiteSpace(ai.TurkceOzet) ? ai.TurkceOzet.Trim() : ham.Ozet;
                        var neden = string.IsNullOrWhiteSpace(ai.NedenOnemli) ? null : Kisalt(ai.NedenOnemli.Trim(), 190);

                        sonuc.Add(new RadarOgesi
                        {
                            Baslik = Kisalt(baslik, 290),
                            Ozet = string.IsNullOrWhiteSpace(ozet) ? null : Kisalt(ozet, 980),
                            NedenOnemli = neden,
                            Link = ham.Link,
                            LinkHash = ham.LinkHash,
                            Kaynak = ham.Kaynak,
                            Kategori = kategori,
                            IlgiAlaniId = ham.IlgiAlaniId,
                            OnemPuani = Math.Clamp(ai.OnemPuani, 1, 10),
                            YayinTarihi = ham.YayinTarihi,
                            EklenmeTarihi = simdi,
                            SonTarihTahmini = sonTarih,
                            AnalizKaynagi = "AI",
                            OkunduMu = false,
                            KaydedildiMi = false,
                            MailGonderildiMi = false,
                            KullaniciId = kullaniciId
                        });
                        aiSayisi++;
                    }
                    else
                    {
                        sonuc.Add(YerelTekAnaliz(kullaniciId, ham, aktifIlgiAlanlari, simdi));
                        yerelSayisi++;
                    }
                }

                return (sonuc, aiSayisi, yerelSayisi, null);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning("Radar Gemini API isteği {Timeout} sn içinde yanıt vermedi.", timeoutSec);
                var yerel = YerelTopluAnaliz(kullaniciId, hamOgeler, aktifIlgiAlanlari);
                return (yerel, 0, yerel.Count, $"Gemini API zaman aşımı ({timeoutSec} sn)");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Radar Gemini API çağrısında hata oluştu; yerel puanlayıcıya geçildi.");
                var yerel = YerelTopluAnaliz(kullaniciId, hamOgeler, aktifIlgiAlanlari);
                return (yerel, 0, yerel.Count, "Gemini bağlantı/servis hatası");
            }
        }

        private static string SystemPromptOlustur(List<IlgiAlani> ilgiAlanlari)
        {
            var bugun = DateTime.Now.ToString("yyyy-MM-dd dddd", TrCulture);
            var sb = new StringBuilder();
            sb.AppendLine("Sen 'Mizan Radar' kişisel haber, finans ve fırsat kürasyon motorusun.");
            sb.AppendLine($"Bugünün yerel tarihi: {bugun}.");
            sb.AppendLine("Görevlerin:");
            sb.AppendLine("1. Sana verilen her ham haber/fırsat öğesini Index numarasıyla analiz et ve aynı Index ile JSON dizisinde döndür.");
            sb.AppendLine("2. ASLA yeni URL veya link üretme; çıktı şemasında link yoktur.");
            sb.AppendLine("3. Başlık İngilizce ise doğal, akıcı Türkçeye çevir (TurkceBaslik). 1-2 cümlelik net, gereksiz dolgusuz Türkçe özet yaz (TurkceOzet).");
            sb.AppendLine("4. Kategori alanı SADECE şunlardan biri olabilir: Dunya, Finans, Egitim, Sertifika, Ozel.");
            sb.AppendLine("5. OnemPuani 1 ile 10 arasında tam sayı olmalı: Kullanıcının aktif ilgi alanlarıyla güçlü eşleşen veya ücretsiz sertifika, burs, kritik ekonomi/teknoloji gelişmesi olan öğelere 8-10; orta düzeylere 5-7; düşük/gürültü haberlere 1-4 ver.");
            sb.AppendLine("6. NedenOnemli alanına 4-6 kelimelik kısa bir etiket yaz (örn. 'Ücretsiz sertifika fırsatı', 'Yapay zeka kritik güncelleme', 'Merkez bankası faiz kararı').");
            sb.AppendLine("7. SonTarihTahmini alanını SADECE başlık veya özette açık bir son başvuru tarihi geçiyorsa 'yyyy-MM-dd' formatında doldur; yoksa null bırak.");

            if (ilgiAlanlari.Any())
            {
                sb.AppendLine("Kullanıcının aktif ilgi alanları:");
                foreach (var i in ilgiAlanlari.Where(x => x.Durum == 1))
                {
                    sb.AppendLine($"- {i.Ad} (Anahtar kelimeler: {i.AnahtarKelimeler ?? "-"})");
                }
            }

            return sb.ToString();
        }

        private static string KullaniciPromptOlustur(List<HamRadarOgesiDto> hamOgeler)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Aşağıdaki öğeleri analiz et ve tüm Index'ler için JSON çıktısı üret:");
            foreach (var h in hamOgeler)
            {
                sb.Append($"[{h.SiraNo}] Başlık: {h.Baslik}");
                if (!string.IsNullOrWhiteSpace(h.Ozet))
                    sb.Append($" | Özet: {h.Ozet}");
                sb.Append($" | Kaynak: {h.Kaynak} | VarsayılanKategori: {h.VarsayilanKategori}");
                if (!string.IsNullOrWhiteSpace(h.IlgiAlaniAdi))
                    sb.Append($" | İlgiDal: {h.IlgiAlaniAdi}");
                sb.AppendLine();
            }
            return sb.ToString();
        }

        private static object IstekGovdesiOlustur(string systemPrompt, string userPrompt)
        {
            // generationConfig içinde YALNIZCA responseMimeType ve responseSchema gönderilir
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
                        parts = new[] { new { text = userPrompt } }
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
                            Ogeler = new
                            {
                                type = "ARRAY",
                                items = new
                                {
                                    type = "OBJECT",
                                    properties = new
                                    {
                                        Index = new { type = "INTEGER" },
                                        TurkceBaslik = new { type = "STRING" },
                                        TurkceOzet = new { type = "STRING" },
                                        Kategori = new
                                        {
                                            type = "STRING",
                                            @enum = new[] { "Dunya", "Finans", "Egitim", "Sertifika", "Ozel" }
                                        },
                                        OnemPuani = new { type = "INTEGER" },
                                        NedenOnemli = new { type = "STRING", nullable = true },
                                        SonTarihTahmini = new { type = "STRING", nullable = true }
                                    },
                                    required = new[] { "Index", "TurkceBaslik", "TurkceOzet", "Kategori", "OnemPuani" }
                                }
                            }
                        },
                        required = new[] { "Ogeler" }
                    }
                }
            };
        }

        private List<GeminiRadarItem>? GeminiYanitiniCozumle(string rawBody)
        {
            try
            {
                using var doc = JsonDocument.Parse(rawBody);
                if (!doc.RootElement.TryGetProperty("candidates", out var candidates) ||
                    candidates.GetArrayLength() == 0)
                    return null;

                var parts = candidates[0].GetProperty("content").GetProperty("parts");
                string? jsonText = null;
                foreach (var part in parts.EnumerateArray())
                {
                    if (part.TryGetProperty("text", out var t) && t.ValueKind == JsonValueKind.String)
                    {
                        jsonText = t.GetString();
                        if (!string.IsNullOrWhiteSpace(jsonText)) break;
                    }
                }

                if (string.IsNullOrWhiteSpace(jsonText)) return null;

                jsonText = jsonText.Trim();
                if (jsonText.StartsWith("```"))
                {
                    var firstNewLine = jsonText.IndexOf('\n');
                    var lastFence = jsonText.LastIndexOf("```", StringComparison.Ordinal);
                    if (firstNewLine >= 0 && lastFence > firstNewLine)
                        jsonText = jsonText[(firstNewLine + 1)..lastFence].Trim();
                }

                var envelope = JsonSerializer.Deserialize<GeminiRadarEnvelope>(jsonText, JsonOptions);
                return envelope?.Ogeler;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Radar Gemini JSON parse hatası.");
                return null;
            }
        }

        private List<RadarOgesi> YerelTopluAnaliz(int kullaniciId, List<HamRadarOgesiDto> hamOgeler, List<IlgiAlani> ilgiAlanlari)
        {
            var simdi = DateTime.Now;
            return hamOgeler.Select(h => YerelTekAnaliz(kullaniciId, h, ilgiAlanlari, simdi)).ToList();
        }

        private static RadarOgesi YerelTekAnaliz(
            int kullaniciId,
            HamRadarOgesiDto ham,
            List<IlgiAlani> ilgiAlanlari,
            DateTime simdi)
        {
            var birlesik = $"{ham.Baslik} {ham.Ozet}".ToLower(TrCulture);
            int puan = 5;
            string kategori = ham.VarsayilanKategori;
            string? neden = null;

            // Sertifika / Eğitim / Burs sinyalleri
            if (IceriyorMu(birlesik, "ücretsiz", "free certification", "free course", "sertifika", "bootcamp", "burs", "scholarship"))
            {
                puan += 3;
                if (IceriyorMu(birlesik, "sertifika", "certification", "bootcamp"))
                {
                    kategori = "Sertifika";
                    neden = "Ücretsiz sertifika / bootcamp fırsatı";
                }
                else
                {
                    kategori = "Egitim";
                    neden = "Eğitim / burs fırsatı";
                }
            }

            // Finans sinyalleri
            if (IceriyorMu(birlesik, "merkez bankası", "faiz", "enflasyon", "borsa", "dolar", "altın", "ekonomi", "yatırım"))
            {
                puan += 2;
                if (kategori == "Dunya") kategori = "Finans";
                neden ??= "Önemli ekonomi ve piyasa gelişmesi";
            }

            // Teknoloji / Yapay Zeka sinyalleri
            if (IceriyorMu(birlesik, "yapay zeka", "artificial intelligence", "llm", "gemini", "openai", ".net", "c#", "yazılım"))
            {
                puan += 2;
                neden ??= "Teknoloji & yapay zeka gelişmesi";
            }

            // Kullanıcının aktif ilgi alanlarıyla eşleşme bonusu
            int? eslesenIlgiId = ham.IlgiAlaniId;
            foreach (var ilgi in ilgiAlanlari.Where(i => i.Durum == 1))
            {
                var terimler = new List<string>();
                if (!string.IsNullOrWhiteSpace(ilgi.Ad)) terimler.Add(ilgi.Ad);
                if (!string.IsNullOrWhiteSpace(ilgi.AnahtarKelimeler))
                    terimler.AddRange(ilgi.AnahtarKelimeler.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

                if (terimler.Any(t => t.Length >= 2 && birlesik.Contains(t.ToLower(TrCulture))))
                {
                    puan += 2;
                    eslesenIlgiId ??= ilgi.Id;
                    neden ??= $"{ilgi.Ad} ilgi alanınla eşleşti";
                    break;
                }
            }

            puan = Math.Clamp(puan, 1, 10);

            return new RadarOgesi
            {
                Baslik = Kisalt(ham.Baslik, 290),
                Ozet = string.IsNullOrWhiteSpace(ham.Ozet) ? null : Kisalt(ham.Ozet, 980),
                NedenOnemli = neden,
                Link = ham.Link,
                LinkHash = ham.LinkHash,
                Kaynak = ham.Kaynak,
                Kategori = GecerliKategoriler.Contains(kategori) ? KategoriNormalize(kategori) : "Dunya",
                IlgiAlaniId = eslesenIlgiId,
                OnemPuani = puan,
                YayinTarihi = ham.YayinTarihi,
                EklenmeTarihi = simdi,
                SonTarihTahmini = null,
                AnalizKaynagi = "Yerel",
                OkunduMu = false,
                KaydedildiMi = false,
                MailGonderildiMi = false,
                KullaniciId = kullaniciId
            };
        }

        private static bool IceriyorMu(string kaynak, params string[] kelimeler)
            => kelimeler.Any(k => kaynak.Contains(k, StringComparison.OrdinalIgnoreCase));

        private static string KategoriNormalize(string k) => k.Trim().ToLowerInvariant() switch
        {
            "dunya" => "Dunya",
            "finans" => "Finans",
            "egitim" => "Egitim",
            "sertifika" => "Sertifika",
            "ozel" => "Ozel",
            _ => "Dunya"
        };

        private static string Kisalt(string metin, int maxLen)
        {
            if (string.IsNullOrEmpty(metin) || metin.Length <= maxLen) return metin;
            return metin[..(maxLen - 1)].TrimEnd() + "…";
        }

        private sealed class GeminiRadarEnvelope
        {
            public List<GeminiRadarItem>? Ogeler { get; set; }
        }

        private sealed class GeminiRadarItem
        {
            public int Index { get; set; }
            public string? TurkceBaslik { get; set; }
            public string? TurkceOzet { get; set; }
            public string? Kategori { get; set; }
            public int OnemPuani { get; set; } = 5;
            public string? NedenOnemli { get; set; }
            public string? SonTarihTahmini { get; set; }
        }
    }
}
