using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Mizan.Data;
using Mizan.Models;
using Mizan.Models.ViewModels;

namespace Mizan.Services
{
    public class RssToplayiciService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly RadarSettings _settings;
        private readonly MizanDbContext _context;
        private readonly ILogger<RssToplayiciService> _logger;

        private static readonly Regex HtmlTagRegex = new("<[^>]+>", RegexOptions.Compiled);
        private static readonly Regex WhitespaceRegex = new(@"\s+", RegexOptions.Compiled);

        public RssToplayiciService(
            IHttpClientFactory httpClientFactory,
            IOptions<RadarSettings> settings,
            MizanDbContext context,
            ILogger<RssToplayiciService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _settings = settings.Value;
            _context = context;
            _logger = logger;
        }

        public async Task<List<HamRadarOgesiDto>> ToplaAsync(
            Kullanici kullanici,
            List<IlgiAlani> aktifIlgiAlanlari,
            CancellationToken cancellationToken = default)
        {
            var kaynaklar = KaynakListesiOlustur(kullanici, aktifIlgiAlanlari);
            if (!kaynaklar.Any())
                return new List<HamRadarOgesiDto>();

            // Bu kullanıcı için daha önce kaydedilmiş LinkHash'leri belleğe al (hızlı mükerrer eleme)
            var mevcutHashler = (await _context.RadarOgeleri
                .AsNoTracking()
                .Where(r => r.KullaniciId == kullanici.Id)
                .Select(r => r.LinkHash)
                .ToListAsync(cancellationToken))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var maksPerKaynak = Math.Clamp(_settings.MaksOgePerKaynak, 2, 20);
            var maksAnaliz = Math.Clamp(_settings.MaksAnalizOgesi, 5, 60);

            var client = _httpClientFactory.CreateClient("RadarRss");

            // Her kaynağı paralel ama kontrollü biçimde çek (en fazla 5 eşzamanlı istek)
            using var concurrency = new SemaphoreSlim(5);
            var tasks = kaynaklar.Select(async kaynak =>
            {
                await concurrency.WaitAsync(cancellationToken);
                try
                {
                    return await TekKaynagiCekAsync(client, kaynak, maksPerKaynak, cancellationToken);
                }
                finally
                {
                    concurrency.Release();
                }
            });

            var sonuclar = await Task.WhenAll(tasks);

            var yeniOgeler = new List<HamRadarOgesiDto>();
            var batchHashler = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var liste in sonuclar)
            {
                foreach (var oge in liste)
                {
                    if (string.IsNullOrWhiteSpace(oge.Link) || string.IsNullOrWhiteSpace(oge.Baslik))
                        continue;

                    if (mevcutHashler.Contains(oge.LinkHash) || !batchHashler.Add(oge.LinkHash))
                        continue;

                    yeniOgeler.Add(oge);
                }
            }

            // En güncel olanları öne al ve üst sınır uygula
            var secilenler = yeniOgeler
                .OrderByDescending(x => x.YayinTarihi)
                .Take(maksAnaliz)
                .ToList();

            for (int i = 0; i < secilenler.Count; i++)
            {
                secilenler[i].SiraNo = i;
            }

            _logger.LogInformation(
                "Radar RSS taraması tamamlandı (Kullanıcı #{KullaniciId}): {KaynakSayisi} kaynak, {YeniSayisi} yeni ham öğe.",
                kullanici.Id, kaynaklar.Count, secilenler.Count);

            return secilenler;
        }

        private List<FeedTanimi> KaynakListesiOlustur(Kullanici kullanici, List<IlgiAlani> aktifIlgiAlanlari)
        {
            var liste = new List<FeedTanimi>();
            var seenUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void Ekle(string url, string varsayilanKategori, int? ilgiId = null, string? ilgiAdi = null)
            {
                if (string.IsNullOrWhiteSpace(url)) return;
                var temiz = url.Trim();
                if (!seenUrls.Add(temiz)) return;
                liste.Add(new FeedTanimi(temiz, varsayilanKategori, ilgiId, ilgiAdi));
            }

            if (_settings.Feeds != null)
            {
                foreach (var u in _settings.Feeds.Dunya ?? Enumerable.Empty<string>())
                    Ekle(u, "Dunya");

                foreach (var u in _settings.Feeds.Finans ?? Enumerable.Empty<string>())
                    Ekle(u, "Finans");

                foreach (var u in _settings.Feeds.EgitimSertifikaTR ?? Enumerable.Empty<string>())
                    Ekle(u, "Sertifika");

                if (kullanici.RadarGlobalKaynakAktif)
                {
                    foreach (var u in _settings.Feeds.EgitimSertifikaEN ?? Enumerable.Empty<string>())
                        Ekle(u, "Sertifika");
                }
            }

            foreach (var ilgi in aktifIlgiAlanlari.Where(i => i.Durum == 1))
            {
                var sorguParcalari = new List<string>();
                if (!string.IsNullOrWhiteSpace(ilgi.Ad))
                    sorguParcalari.Add(ilgi.Ad.Trim());

                if (!string.IsNullOrWhiteSpace(ilgi.AnahtarKelimeler))
                {
                    var kelimeler = ilgi.AnahtarKelimeler
                        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .Take(4);
                    sorguParcalari.AddRange(kelimeler);
                }

                var birlesik = string.Join(" OR ", sorguParcalari
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Select(k => k.Contains(' ') ? $"\"{k}\"" : k));

                if (string.IsNullOrWhiteSpace(birlesik)) continue;

                var trUrl = $"https://news.google.com/rss/search?q={Uri.EscapeDataString(birlesik)}&hl=tr&gl=TR&ceid=TR:tr";
                Ekle(trUrl, "Ozel", ilgi.Id, ilgi.Ad);

                if (kullanici.RadarGlobalKaynakAktif &&
                    string.Equals(ilgi.DilTercihi, "TR+EN", StringComparison.OrdinalIgnoreCase))
                {
                    var enSorgu = IngilizceSorguOlustur(ilgi);
                    if (!string.IsNullOrWhiteSpace(enSorgu))
                    {
                        var enUrl = $"https://news.google.com/rss/search?q={Uri.EscapeDataString(enSorgu)}&hl=en-US&gl=US&ceid=US:en";
                        Ekle(enUrl, "Ozel", ilgi.Id, ilgi.Ad);
                    }
                }
            }

            return liste;
        }

        private static string IngilizceSorguOlustur(IlgiAlani ilgi)
        {
            var adLower = (ilgi.Ad ?? string.Empty).ToLower(new CultureInfo("tr-TR"));
            var kelimeler = (ilgi.AnahtarKelimeler ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(k => k.All(c => c < 128)) // ASCII / İngilizce terimler
                .Take(3)
                .ToList();

            if (kelimeler.Any())
                return string.Join(" OR ", kelimeler.Select(k => k.Contains(' ') ? $"\"{k}\"" : k));

            if (adLower.Contains("yapay zeka") || adLower.Contains("ai"))
                return "\"artificial intelligence\" OR LLM OR Gemini";
            if (adLower.Contains("yazılım") || adLower.Contains(".net"))
                return "\".NET\" OR \"software engineering\" OR developer";
            if (adLower.Contains("sertifika") || adLower.Contains("bootcamp") || adLower.Contains("eğitim"))
                return "\"free certification\" OR bootcamp OR scholarship";
            if (adLower.Contains("finans") || adLower.Contains("ekonomi"))
                return "\"global economy\" OR finance OR markets";
            if (adLower.Contains("dünya"))
                return "\"world news\" OR technology";

            return ilgi.Ad ?? string.Empty;
        }

        private async Task<List<HamRadarOgesiDto>> TekKaynagiCekAsync(
            HttpClient client,
            FeedTanimi kaynak,
            int maksOge,
            CancellationToken cancellationToken)
        {
            var liste = new List<HamRadarOgesiDto>();
            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(TimeSpan.FromSeconds(9));

                using var request = new HttpRequestMessage(HttpMethod.Get, kaynak.Url);
                request.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (compatible; MizanRadar/1.0; +https://mizan.local)");
                request.Headers.TryAddWithoutValidation("Accept", "application/rss+xml, application/atom+xml, application/xml, text/xml;q=0.9, */*;q=0.8");

                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cts.Token);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("RSS kaynağı erişilemedi ({StatusCode}): {Url}", (int)response.StatusCode, kaynak.Url);
                    return liste;
                }

                var xmlIcerik = await response.Content.ReadAsStringAsync(cts.Token);
                if (string.IsNullOrWhiteSpace(xmlIcerik))
                    return liste;

                var doc = XDocument.Parse(xmlIcerik, LoadOptions.None);
                var root = doc.Root;
                if (root == null) return liste;

                var isAtom = string.Equals(root.Name.LocalName, "feed", StringComparison.OrdinalIgnoreCase);

                if (isAtom)
                {
                    var feedTitle = TemizMetin(root.Elements().FirstOrDefault(e => e.Name.LocalName == "title")?.Value, 100);
                    var entries = root.Elements().Where(e => e.Name.LocalName == "entry").Take(maksOge);

                    foreach (var entry in entries)
                    {
                        var baslik = TemizMetin(entry.Elements().FirstOrDefault(e => e.Name.LocalName == "title")?.Value, 280);
                        var linkEl = entry.Elements().FirstOrDefault(e =>
                            e.Name.LocalName == "link" &&
                            (e.Attribute("rel") == null || e.Attribute("rel")!.Value == "alternate"))
                            ?? entry.Elements().FirstOrDefault(e => e.Name.LocalName == "link");
                        var link = (linkEl?.Attribute("href")?.Value ?? linkEl?.Value ?? string.Empty).Trim();
                        var ozetRaw = entry.Elements().FirstOrDefault(e => e.Name.LocalName == "summary")?.Value
                            ?? entry.Elements().FirstOrDefault(e => e.Name.LocalName == "content")?.Value;
                        var tarihRaw = entry.Elements().FirstOrDefault(e => e.Name.LocalName == "published")?.Value
                            ?? entry.Elements().FirstOrDefault(e => e.Name.LocalName == "updated")?.Value;
                        var kaynakAdi = TemizMetin(
                            entry.Elements().FirstOrDefault(e => e.Name.LocalName == "source")?.Elements().FirstOrDefault(e => e.Name.LocalName == "title")?.Value
                            ?? feedTitle, 110);

                        OgeEkle(liste, baslik, ozetRaw, link, kaynakAdi, tarihRaw, kaynak);
                    }
                }
                else
                {
                    var channel = root.Elements().FirstOrDefault(e => e.Name.LocalName == "channel") ?? root;
                    var channelTitle = TemizMetin(channel.Elements().FirstOrDefault(e => e.Name.LocalName == "title")?.Value, 100);
                    var items = channel.Elements().Where(e => e.Name.LocalName == "item").Take(maksOge);

                    foreach (var item in items)
                    {
                        var baslik = TemizMetin(item.Elements().FirstOrDefault(e => e.Name.LocalName == "title")?.Value, 280);
                        var link = (item.Elements().FirstOrDefault(e => e.Name.LocalName == "link")?.Value ?? string.Empty).Trim();
                        var ozetRaw = item.Elements().FirstOrDefault(e => e.Name.LocalName == "description")?.Value
                            ?? item.Elements().FirstOrDefault(e => e.Name.LocalName == "encoded")?.Value;
                        var tarihRaw = item.Elements().FirstOrDefault(e => e.Name.LocalName == "pubDate")?.Value
                            ?? item.Elements().FirstOrDefault(e => e.Name.LocalName == "date")?.Value;
                        var sourceEl = item.Elements().FirstOrDefault(e => e.Name.LocalName == "source");
                        var kaynakAdi = TemizMetin(sourceEl?.Value ?? channelTitle, 110);

                        // Google News başlıklarında sonda " - Kaynak Adı" varsa temizle ve kaynak boşsa oradan al
                        if (!string.IsNullOrWhiteSpace(baslik))
                        {
                            var dashIdx = baslik.LastIndexOf(" - ", StringComparison.Ordinal);
                            if (dashIdx > 18 && dashIdx < baslik.Length - 3)
                            {
                                var sondakiKaynak = baslik[(dashIdx + 3)..].Trim();
                                if (string.IsNullOrWhiteSpace(kaynakAdi) || kaynakAdi.Contains("Google", StringComparison.OrdinalIgnoreCase))
                                    kaynakAdi = Kisalt(sondakiKaynak, 110);
                                baslik = baslik[..dashIdx].Trim();
                            }
                        }

                        OgeEkle(liste, baslik, ozetRaw, link, kaynakAdi, tarihRaw, kaynak);
                    }
                }
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning("RSS kaynağı zaman aşımına uğradı: {Url}", kaynak.Url);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "RSS kaynağı okunurken hata oluştu: {Url}", kaynak.Url);
            }

            return liste;
        }

        private static void OgeEkle(
            List<HamRadarOgesiDto> hedef,
            string baslik,
            string? ozetRaw,
            string link,
            string kaynakAdi,
            string? tarihRaw,
            FeedTanimi kaynak)
        {
            if (string.IsNullOrWhiteSpace(baslik) || string.IsNullOrWhiteSpace(link))
                return;

            if (!Uri.TryCreate(link, UriKind.Absolute, out var parsedUri) ||
                (parsedUri.Scheme != Uri.UriSchemeHttp && parsedUri.Scheme != Uri.UriSchemeHttps))
                return;

            var temizOzet = TemizMetin(ozetRaw, 300);
            if (string.Equals(temizOzet, baslik, StringComparison.OrdinalIgnoreCase))
                temizOzet = string.Empty;

            var linkHash = LinkHashUret(link);
            var yayinTarihi = TarihCozumle(tarihRaw);
            var sonKaynak = string.IsNullOrWhiteSpace(kaynakAdi) ? parsedUri.Host.Replace("www.", "") : kaynakAdi;

            hedef.Add(new HamRadarOgesiDto
            {
                Baslik = Kisalt(baslik, 290),
                Ozet = string.IsNullOrWhiteSpace(temizOzet) ? null : Kisalt(temizOzet, 300),
                Link = Kisalt(link, 1490),
                LinkHash = linkHash,
                Kaynak = Kisalt(sonKaynak, 115),
                VarsayilanKategori = kaynak.VarsayilanKategori,
                IlgiAlaniId = kaynak.IlgiAlaniId,
                IlgiAlaniAdi = kaynak.IlgiAlaniAdi,
                YayinTarihi = yayinTarihi
            });
        }

        public static string LinkHashUret(string url)
        {
            var normalized = NormalizeUrl(url);
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }

        private static string NormalizeUrl(string url)
        {
            var trimmed = (url ?? string.Empty).Trim();
            if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
                return trimmed.ToLowerInvariant();

            var builder = new UriBuilder(uri)
            {
                Scheme = uri.Scheme.ToLowerInvariant(),
                Host = uri.Host.ToLowerInvariant(),
                Fragment = string.Empty
            };

            if ((builder.Scheme == "http" && builder.Port == 80) ||
                (builder.Scheme == "https" && builder.Port == 443))
            {
                builder.Port = -1;
            }

            if (!string.IsNullOrEmpty(builder.Query))
            {
                var kept = builder.Query.TrimStart('?')
                    .Split('&', StringSplitOptions.RemoveEmptyEntries)
                    .Where(p => !p.StartsWith("utm_", StringComparison.OrdinalIgnoreCase) &&
                                !p.StartsWith("fbclid=", StringComparison.OrdinalIgnoreCase) &&
                                !p.StartsWith("gclid=", StringComparison.OrdinalIgnoreCase))
                    .ToList();
                builder.Query = kept.Count > 0 ? string.Join("&", kept) : string.Empty;
            }

            var result = builder.Uri.AbsoluteUri.TrimEnd('/');
            return result;
        }

        private static string TemizMetin(string? raw, int maxLen)
        {
            if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
            var decoded = WebUtility.HtmlDecode(raw);
            var noHtml = HtmlTagRegex.Replace(decoded, " ");
            var decodedAgain = WebUtility.HtmlDecode(noHtml);
            var collapsed = WhitespaceRegex.Replace(decodedAgain, " ").Trim();
            return Kisalt(collapsed, maxLen);
        }

        private static string Kisalt(string metin, int maxLen)
        {
            if (string.IsNullOrEmpty(metin) || metin.Length <= maxLen) return metin;
            return metin[..(maxLen - 1)].TrimEnd() + "…";
        }

        private static DateTime TarihCozumle(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return DateTime.Now;
            if (DateTimeOffset.TryParse(raw.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var dto))
            {
                var yerel = dto.ToLocalTime().DateTime;
                // Aşırı gelecek tarihleri engelle
                if (yerel > DateTime.Now.AddDays(1)) return DateTime.Now;
                return yerel;
            }
            return DateTime.Now;
        }

        private sealed record FeedTanimi(string Url, string VarsayilanKategori, int? IlgiAlaniId, string? IlgiAlaniAdi);
    }
}
