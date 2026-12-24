using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Mizan.Data;
using Mizan.Models;
using Mizan.Models.ViewModels;

namespace Mizan.Services
{
    public class RadarTaramaKoordinatorService
    {
        private readonly MizanDbContext _context;
        private readonly RssToplayiciService _rssToplayici;
        private readonly RadarAnalizService _analizService;
        private readonly IEmailService _emailService;
        private readonly RadarSettings _settings;
        private readonly ILogger<RadarTaramaKoordinatorService> _logger;

        private static readonly ConcurrentDictionary<int, SemaphoreSlim> KullaniciKilitleri = new();
        private static readonly CultureInfo TrCulture = new("tr-TR");

        public RadarTaramaKoordinatorService(
            MizanDbContext context,
            RssToplayiciService rssToplayici,
            RadarAnalizService analizService,
            IEmailService emailService,
            IOptions<RadarSettings> settings,
            ILogger<RadarTaramaKoordinatorService> logger)
        {
            _context = context;
            _rssToplayici = rssToplayici;
            _analizService = analizService;
            _emailService = emailService;
            _settings = settings.Value;
            _logger = logger;
        }

        /// <summary>
        /// Kullanıcının hiç ilgi alanı yoksa 5 varsayılan ilgi dalını otomatik oluşturur.
        /// </summary>
        public async Task VarsayilanIlgiAlanlariniSaglaAsync(int kullaniciId, CancellationToken cancellationToken = default)
        {
            var varMi = await _context.IlgiAlanlari
                .AsNoTracking()
                .AnyAsync(i => i.KullaniciId == kullaniciId, cancellationToken);

            if (varMi) return;

            var varsayilanlar = new List<IlgiAlani>
            {
                new() { Ad = "Yapay Zeka", AnahtarKelimeler = "yapay zeka, LLM, AI, Gemini, makine öğrenmesi", Ikon = "🤖", DilTercihi = "TR+EN", Durum = 1, KullaniciId = kullaniciId },
                new() { Ad = "Yazılım & .NET", AnahtarKelimeler = ".NET, C#, ASP.NET Core, yazılım geliştirme, GitHub", Ikon = "💻", DilTercihi = "TR+EN", Durum = 1, KullaniciId = kullaniciId },
                new() { Ad = "Finans & Ekonomi", AnahtarKelimeler = "ekonomi, faiz, merkez bankası, borsa, enflasyon", Ikon = "💹", DilTercihi = "TR", Durum = 1, KullaniciId = kullaniciId },
                new() { Ad = "Dünya Gündemi", AnahtarKelimeler = "dünya gündemi, küresel ekonomi, teknoloji haberleri", Ikon = "🌍", DilTercihi = "TR+EN", Durum = 1, KullaniciId = kullaniciId },
                new() { Ad = "Sertifika & Bootcamp", AnahtarKelimeler = "ücretsiz sertifika, bootcamp, burs, free certification, scholarship", Ikon = "🎓", DilTercihi = "TR+EN", Durum = 1, KullaniciId = kullaniciId }
            };

            _context.IlgiAlanlari.AddRange(varsayilanlar);
            await _context.SaveChangesAsync(cancellationToken);
        }

        /// <summary>
        /// Belirtilen kullanıcı için RSS taraması + Gemini/Yerel analiz + kayıt + kritik bildirim/mail akışını yürütür.
        /// </summary>
        public async Task<RadarTaramaSonucDto> KullaniciIcinTaraAsync(
            int kullaniciId,
            bool manuelMi,
            bool kritikMailGonder = true,
            CancellationToken cancellationToken = default)
        {
            var kilit = KullaniciKilitleri.GetOrAdd(kullaniciId, _ => new SemaphoreSlim(1, 1));
            if (!await kilit.WaitAsync(TimeSpan.FromSeconds(2), cancellationToken))
            {
                return new RadarTaramaSonucDto
                {
                    Basarili = false,
                    BeklemeSuresiAktif = true,
                    KalanSaniye = 15,
                    Mesaj = "Tarama şu anda zaten devam ediyor, lütfen birkaç saniye bekleyin."
                };
            }

            try
            {
                var kullanici = await _context.Kullanicilar
                    .FirstOrDefaultAsync(k => k.Id == kullaniciId && k.Durum == 1, cancellationToken);

                if (kullanici == null)
                {
                    return new RadarTaramaSonucDto { Basarili = false, Mesaj = "Kullanıcı bulunamadı." };
                }

                // Manuel tarama bekleme süresi (rate limit)
                if (manuelMi && kullanici.SonRadarTaramaTarihi.HasValue)
                {
                    var beklemeDk = Math.Max(0, _settings.ManuelTaramaBeklemeDakika);
                    if (beklemeDk > 0)
                    {
                        var gecen = DateTime.Now - kullanici.SonRadarTaramaTarihi.Value;
                        var kalan = TimeSpan.FromMinutes(beklemeDk) - gecen;
                        if (kalan.TotalSeconds > 2)
                        {
                            var kalanSn = (int)Math.Ceiling(kalan.TotalSeconds);
                            return new RadarTaramaSonucDto
                            {
                                Basarili = false,
                                BeklemeSuresiAktif = true,
                                KalanSaniye = kalanSn,
                                Mesaj = $"Yeni tarama için {kalanSn} saniye beklemeniz gerekiyor."
                            };
                        }
                    }
                }

                await VarsayilanIlgiAlanlariniSaglaAsync(kullaniciId, cancellationToken);

                var aktifIlgiAlanlari = await _context.IlgiAlanlari
                    .AsNoTracking()
                    .Where(i => i.KullaniciId == kullaniciId && i.Durum == 1)
                    .ToListAsync(cancellationToken);

                var hamOgeler = await _rssToplayici.ToplaAsync(kullanici, aktifIlgiAlanlari, cancellationToken);
                var simdi = DateTime.Now;

                if (hamOgeler.Count == 0)
                {
                    kullanici.SonRadarTaramaTarihi = simdi;
                    await _context.SaveChangesAsync(cancellationToken);

                    return new RadarTaramaSonucDto
                    {
                        Basarili = true,
                        ToplananHamSayisi = 0,
                        YeniEklenenSayisi = 0,
                        TaramaZamani = simdi,
                        Mesaj = "Tarama tamamlandı; kaynaklarda henüz yeni öğe bulunmadı."
                    };
                }

                var (analizEdilenler, aiSayisi, yerelSayisi, fallbackNedeni) =
                    await _analizService.AnalizEtAsync(kullaniciId, hamOgeler, aktifIlgiAlanlari, cancellationToken);

                // Son bir kez DB mükerrer kontrolü yap
                var adayHashler = analizEdilenler.Select(a => a.LinkHash).Distinct().ToList();
                var mevcutHashler = (await _context.RadarOgeleri
                    .AsNoTracking()
                    .Where(r => r.KullaniciId == kullaniciId && adayHashler.Contains(r.LinkHash))
                    .Select(r => r.LinkHash)
                    .ToListAsync(cancellationToken))
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                var eklenecekler = analizEdilenler
                    .Where(a => !mevcutHashler.Contains(a.LinkHash))
                    .ToList();

                if (eklenecekler.Count > 0)
                {
                    _context.RadarOgeleri.AddRange(eklenecekler);
                }

                kullanici.SonRadarTaramaTarihi = simdi;
                await _context.SaveChangesAsync(cancellationToken);

                // Kritik fırsat bildirimi & e-postası (max 5 öğe, tek birleşik e-posta)
                int kritikMailSayisi = 0;
                if (kritikMailGonder && eklenecekler.Count > 0)
                {
                    kritikMailSayisi = await KritikBildirimVeMailIsleAsync(kullanici, cancellationToken);
                }

                var ozetMesaj = eklenecekler.Count > 0
                    ? $"{eklenecekler.Count} yeni öğe eklendi ({aiSayisi} AI, {yerelSayisi} Yerel)."
                    : "Tüm öğeler zaten listenizde mevcut.";

                return new RadarTaramaSonucDto
                {
                    Basarili = true,
                    ToplananHamSayisi = hamOgeler.Count,
                    YeniEklenenSayisi = eklenecekler.Count,
                    AiAnalizSayisi = aiSayisi,
                    YerelAnalizSayisi = yerelSayisi,
                    KritikMailOgeSayisi = kritikMailSayisi,
                    FallbackNedeni = fallbackNedeni,
                    TaramaZamani = simdi,
                    Mesaj = ozetMesaj
                };
            }
            finally
            {
                kilit.Release();
            }
        }

        /// <returns>E-postayla gerçekten gönderilen öğe sayısı.</returns>
        internal async Task<int> KritikBildirimVeMailIsleAsync(Kullanici kullanici, CancellationToken cancellationToken)
        {
            var esik = Math.Clamp(kullanici.RadarKritikEsik, 1, 10);
            var sonYirmiDortSaat = DateTime.Now.AddHours(-24);

            var adaylar = await _context.RadarOgeleri
                .Where(r => r.KullaniciId == kullanici.Id
                            && !r.MailGonderildiMi
                            && r.OnemPuani >= esik
                            && r.EklenmeTarihi >= sonYirmiDortSaat)
                .OrderByDescending(r => r.OnemPuani)
                .ThenByDescending(r => r.YayinTarihi)
                .ToListAsync(cancellationToken);

            if (adaylar.Count == 0) return 0;

            // Uygulama içi bildirim: en fazla 30 dakikada bir ve yalnızca son bildirimden sonra eklenen öğeler için.
            // (E-postası gidemeyen öğeler aday kalmaya devam eder; aynı haberler tekrar tekrar bildirilmemeli.)
            var sonBildirim = await _context.Bildirimler
                .AsNoTracking()
                .Where(b => b.KullaniciId == kullanici.Id && b.Tur == "Radar")
                .MaxAsync(b => (DateTime?)b.OlusturmaTarihi, cancellationToken);

            var bildirilecekler = adaylar
                .Where(o => sonBildirim == null || o.EklenmeTarihi > sonBildirim)
                .Take(5)
                .ToList();

            if (bildirilecekler.Count > 0 && (sonBildirim == null || sonBildirim < DateTime.Now.AddMinutes(-30)))
            {
                var ilkBaslik = bildirilecekler[0].Baslik;
                var mesaj = bildirilecekler.Count == 1
                    ? $"{ilkBaslik} (Önem: {bildirilecekler[0].OnemPuani}/10)"
                    : $"{bildirilecekler.Count} kritik fırsat/haber yakalandı. Öne çıkan: {ilkBaslik}";

                _context.Bildirimler.Add(new Bildirim
                {
                    Baslik = "📡 Mizan Radar · Kritik Fırsat",
                    Mesaj = mesaj.Length > 490 ? mesaj[..489] + "…" : mesaj,
                    Tur = "Radar",
                    OkunduMu = false,
                    OlusturmaTarihi = DateTime.Now,
                    IlgiliUrl = "/Radar",
                    KullaniciId = kullanici.Id
                });
                await _context.SaveChangesAsync(cancellationToken);
            }

            if (!kullanici.RadarKritikMailAktif || string.IsNullOrWhiteSpace(kullanici.Email))
                return 0;

            // İki kritik mail arasında en az KritikMailBeklemeDakika süre geçmiş olmalı
            var beklemeDk = Math.Clamp(kullanici.KritikMailBeklemeDakika, 5, 1440);
            if (kullanici.SonKritikMailTarihi.HasValue)
            {
                var gecenDk = (DateTime.Now - kullanici.SonKritikMailTarihi.Value).TotalMinutes;
                if (gecenDk < beklemeDk)
                {
                    _logger.LogInformation(
                        "Radar kritik mail bekleme süresi aktif (Kullanıcı #{Id}, kalan: {Kalan:F0} dk).",
                        kullanici.Id, beklemeDk - gecenDk);
                    return 0;
                }
            }

            var kritikOgeler = adaylar.Take(5).ToList();
            var konu = kritikOgeler.Count == 1
                ? $"Mizan Radar Kritik: {kritikOgeler[0].Baslik}"
                : $"Mizan Radar: {kritikOgeler.Count} Kritik Fırsat & Haber";

            var html = KritikMailHtmlOlustur(kullanici, kritikOgeler);
            var gonderildi = await _emailService.SendEmailAsync(kullanici.Email.Trim(), konu, html, cancellationToken);

            // Bekleme süresi başarısız denemede de işler; e-posta servisi her taramada yeniden zorlanmaz
            kullanici.SonKritikMailTarihi = DateTime.Now;
            if (gonderildi)
            {
                foreach (var oge in kritikOgeler)
                {
                    oge.MailGonderildiMi = true;
                }
            }
            await _context.SaveChangesAsync(cancellationToken);

            if (!gonderildi)
            {
                _logger.LogWarning(
                    "Radar kritik fırsat maili gönderilemedi (Kullanıcı #{Id}, Öğe: {Adet}); bekleme süresinden sonra yeniden denenecek.",
                    kullanici.Id, kritikOgeler.Count);
                return 0;
            }

            _logger.LogInformation(
                "Radar kritik fırsat maili gönderildi (Kullanıcı #{Id}, Öğe: {Adet}).",
                kullanici.Id, kritikOgeler.Count);

            return kritikOgeler.Count;
        }

        /// <summary>
        /// Sabah / Öğle / Akşam veya manuel test HTML Radar Bültenini oluşturur ve mevcut IEmailService ile gönderir.
        /// Planlı gönderim başarılıysa dahil edilen öğelerin MailGonderildiMi değerini true yapar.
        /// SonRadarSlotAnahtari başarısız denemede de kaydedilir; öğeler bir sonraki bültene kalır.
        /// </summary>
        public async Task<(bool Basarili, string Mesaj, int OgeSayisi)> GunlukBultenGonderAsync(
            int kullaniciId,
            bool testModu = false,
            string? slotAdi = null,
            CancellationToken cancellationToken = default)
        {
            var kullanici = await _context.Kullanicilar
                .FirstOrDefaultAsync(k => k.Id == kullaniciId && k.Durum == 1, cancellationToken);

            if (kullanici == null)
                return (false, "Kullanıcı bulunamadı.", 0);

            if (string.IsNullOrWhiteSpace(kullanici.Email))
                return (false, "Bülten göndermek için önce Profil sayfasından e-posta adresinizi tanımlayın.", 0);

            var mevcutSayi = await _context.RadarOgeleri
                .AsNoTracking()
                .CountAsync(r => r.KullaniciId == kullaniciId, cancellationToken);

            if (mevcutSayi == 0)
            {
                await KullaniciIcinTaraAsync(kullaniciId, manuelMi: false, kritikMailGonder: false, cancellationToken);
            }

            var sinirTarih = DateTime.Now.AddDays(-7);
            var bultenOgeleri = await _context.RadarOgeleri
                .Include(r => r.IlgiAlani)
                .Where(r => r.KullaniciId == kullaniciId && r.EklenmeTarihi >= sinirTarih)
                .OrderBy(r => r.MailGonderildiMi)
                .ThenByDescending(r => r.OnemPuani)
                .ThenByDescending(r => r.YayinTarihi)
                .Take(16)
                .ToListAsync(cancellationToken);

            if (bultenOgeleri.Count == 0)
            {
                bultenOgeleri = await _context.RadarOgeleri
                    .Include(r => r.IlgiAlani)
                    .Where(r => r.KullaniciId == kullaniciId)
                    .OrderBy(r => r.MailGonderildiMi)
                    .ThenByDescending(r => r.OnemPuani)
                    .ThenByDescending(r => r.YayinTarihi)
                    .Take(12)
                    .ToListAsync(cancellationToken);
            }

            if (bultenOgeleri.Count == 0)
                return (false, "Bülten için henüz haber/fırsat öğesi toplanamadı. İnternet bağlantınızı kontrol edip tekrar deneyin.", 0);

            var simdi = DateTime.Now;
            var tarihMetin = simdi.ToString("d MMMM yyyy", TrCulture);
            var (slotBaslik, selamlama) = slotAdi switch
            {
                "Sabah" => ("Sabah Bülteni", "Günaydın"),
                "Ogle" => ("Öğle Bülteni", "İyi günler"),
                "Aksam" => ("Akşam Bülteni", "İyi akşamlar"),
                _ => ("Günlük Bülten", "Merhaba")
            };

            var konu = testModu
                ? $"Mizan Radar Bülteni (Test) — {tarihMetin}"
                : $"Mizan Radar {slotBaslik} — {tarihMetin}";

            var html = GunlukBultenHtmlOlustur(kullanici, bultenOgeleri, tarihMetin, slotBaslik, selamlama);
            var gonderildi = await _emailService.SendEmailAsync(kullanici.Email.Trim(), konu, html, cancellationToken);

            if (!testModu)
            {
                if (gonderildi)
                {
                    foreach (var oge in bultenOgeleri)
                    {
                        oge.MailGonderildiMi = true;
                    }
                    kullanici.SonRadarBultenTarihi = simdi;
                }
                if (!string.IsNullOrWhiteSpace(slotAdi))
                {
                    kullanici.SonRadarSlotAnahtari = SlotIsaretle(kullanici.SonRadarSlotAnahtari, simdi, slotAdi);
                }
                await _context.SaveChangesAsync(cancellationToken);
            }

            if (!gonderildi)
                return (false, $"Bülten {kullanici.Email} adresine gönderilemedi. E-posta ayarlarını ve Profil'deki adresi kontrol edin.", 0);

            return (true, $"Radar {slotBaslik.ToLower(TrCulture)} ({bultenOgeleri.Count} öğe) {kullanici.Email} adresine gönderildi.", bultenOgeleri.Count);
        }

        /// <summary>
        /// Bugün denenmiş bülten saatlerini tek alanda biriktirir: "2026-12-24_Sabah_Ogle". Gün değişince baştan başlar.
        /// </summary>
        internal static string SlotIsaretle(string? kayit, DateTime simdi, string slotAdi)
        {
            var gun = simdi.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (kayit?.StartsWith(gun, StringComparison.Ordinal) != true) return $"{gun}_{slotAdi}";
            return SlotDenendi(kayit, simdi, slotAdi) ? kayit : $"{kayit}_{slotAdi}";
        }

        private static bool SlotDenendi(string? kayit, DateTime simdi, string slotAdi)
        {
            var parcalar = (kayit ?? "").Split('_');
            return parcalar[0] == simdi.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) && parcalar.Contains(slotAdi);
        }

        /// <summary>Şu an [saat, saat + 90 dk) penceresinde olan ve bugün henüz denenmemiş ilk bülten.</summary>
        internal static string? SiradakiSlot(Kullanici k, DateTime simdi)
        {
            var slotlar = new (string Ad, bool Aktif, string Saat)[]
            {
                ("Sabah", k.RadarSabahAktif, string.IsNullOrWhiteSpace(k.RadarSabahSaat) ? k.RadarBultenSaati : k.RadarSabahSaat),
                ("Ogle", k.RadarOgleAktif, k.RadarOgleSaat),
                ("Aksam", k.RadarAksamAktif, k.RadarAksamSaat)
            };

            foreach (var slot in slotlar)
            {
                var zaman = simdi.Date.Add(SaatCozumle(slot.Saat));
                if (slot.Aktif && simdi >= zaman && simdi < zaman.AddMinutes(90) && !SlotDenendi(k.SonRadarSlotAnahtari, simdi, slot.Ad))
                    return slot.Ad;
            }

            return null;
        }

        /// <summary>
        /// RadarBackgroundService tarafından her 15 dakikada bir çağrılır.
        /// Sabah / Öğle / Akşam slotlarını 90 dakikalık pencere içinde kontrol eder; geç açılışta eski slotları peş peşe göndermez.
        /// </summary>
        public async Task ArkaPlanKontroluYapAsync(CancellationToken cancellationToken = default)
        {
            var simdi = DateTime.Now;
            var taramaAraligiDk = Math.Clamp(_settings.TaramaAraligiDakika, 15, 720);

            var kullanicilar = await _context.Kullanicilar
                .AsNoTracking()
                .Where(k => k.Durum == 1 && (k.RadarMailAktif || k.RadarKritikMailAktif))
                .ToListAsync(cancellationToken);

            foreach (var k in kullanicilar)
            {
                if (cancellationToken.IsCancellationRequested) break;

                try
                {
                    var emailVar = !string.IsNullOrWhiteSpace(k.Email);
                    var tetiklenecekSlot = k.RadarMailAktif && emailVar ? SiradakiSlot(k, simdi) : null;

                    if (tetiklenecekSlot != null)
                    {
                        await KullaniciIcinTaraAsync(k.Id, manuelMi: false, kritikMailGonder: false, cancellationToken);
                        await GunlukBultenGonderAsync(k.Id, testModu: false, slotAdi: tetiklenecekSlot, cancellationToken);
                        continue;
                    }

                    // Periyodik tarama zamanı geldiyse tara ve kritik öğe varsa (cooldown uygunsa) tek birleşik mail + bildirim gönder
                    var taramaGerekli = !k.SonRadarTaramaTarihi.HasValue
                        || (simdi - k.SonRadarTaramaTarihi.Value).TotalMinutes >= taramaAraligiDk;

                    if (taramaGerekli)
                    {
                        await KullaniciIcinTaraAsync(k.Id, manuelMi: false, kritikMailGonder: true, cancellationToken);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Radar arka plan kontrolünde kullanıcı #{KullaniciId} için hata oluştu.", k.Id);
                }
            }
        }

        /// <summary>
        /// Kaydedilmemiş, okunmuş ve 30 günden eski Radar öğelerini temizler (retention).
        /// </summary>
        public async Task<int> EskiOkunmusOgeleriTemizleAsync(CancellationToken cancellationToken = default)
        {
            var sinir = DateTime.Now.AddDays(-30);
            var silinecekler = await _context.RadarOgeleri
                .Where(r => !r.KaydedildiMi && r.OkunduMu && r.EklenmeTarihi < sinir)
                .ToListAsync(cancellationToken);

            if (silinecekler.Count == 0)
            {
                _logger.LogInformation("Mizan Radar retention kontrolü: temizlenecek 30 günden eski okunmuş öğe yok.");
                return 0;
            }

            _context.RadarOgeleri.RemoveRange(silinecekler);
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Mizan Radar retention temizliği tamamlandı: {SilinenSayisi} eski okunmuş öğe silindi.",
                silinecekler.Count);

            return silinecekler.Count;
        }

        private static TimeSpan SaatCozumle(string? saatMetin)
        {
            if (!string.IsNullOrWhiteSpace(saatMetin) &&
                TimeSpan.TryParseExact(saatMetin.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out var ts))
            {
                return ts;
            }
            return new TimeSpan(8, 30, 0);
        }

        private static string GunlukBultenHtmlOlustur(
            Kullanici kullanici,
            List<RadarOgesi> ogeler,
            string tarihMetin,
            string slotBaslik = "Günlük Bülten",
            string selamlama = "Günaydın")
        {
            var ad = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(kullanici.AdSoyad) ? kullanici.KullaniciAdi : kullanici.AdSoyad);

            var dunya = ogeler.Where(o => o.Kategori == "Dunya").Take(4).ToList();
            var finans = ogeler.Where(o => o.Kategori == "Finans").Take(4).ToList();
            var sertifikaEgitim = ogeler.Where(o => o.Kategori is "Sertifika" or "Egitim").Take(4).ToList();
            var ilgiDallari = ogeler.Where(o => o.Kategori == "Ozel" || o.IlgiAlaniId.HasValue).Take(5).ToList();

            var sb = new StringBuilder();
            sb.Append($@"<!DOCTYPE html>
<html lang='tr'>
<body style='margin:0;padding:24px 12px;background:#121214;font-family:-apple-system,BlinkMacSystemFont,Segoe UI,Inter,sans-serif;color:#f4f4f5;'>
  <div style='max-width:620px;margin:0 auto;background:#1c1c20;border:1px solid #2e2e34;border-radius:14px;overflow:hidden;'>
    <div style='padding:24px 28px;border-bottom:1px solid #2e2e34;background:#18181b;'>
      <div style='font-size:12px;letter-spacing:0.08em;text-transform:uppercase;color:#a1a1aa;'>MİZAN RADAR · {WebUtility.HtmlEncode(slotBaslik.ToUpper(TrCulture))}</div>
      <h1 style='margin:6px 0 4px;font-size:21px;font-weight:600;color:#f4f4f5;'>{WebUtility.HtmlEncode(selamlama)} {ad}</h1>
      <div style='font-size:13px;color:#a1a1aa;'>{WebUtility.HtmlEncode(tarihMetin)} · Senin için derlenen {ogeler.Count} öne çıkan başlık</div>
    </div>
    <div style='padding:20px 28px;'>");

            BolumYaz(sb, "🌍 Dünya Gündemi", dunya);
            BolumYaz(sb, "💹 Finans & Ekonomi", finans);
            BolumYaz(sb, "🎓 Sertifika & Eğitim Fırsatları", sertifikaEgitim);
            BolumYaz(sb, "📡 İlgi Dallarım", ilgiDallari);

            sb.Append(@"
    </div>
    <div style='padding:16px 28px;border-top:1px solid #2e2e34;background:#18181b;font-size:12px;color:#71717a;text-align:center;'>
      Mizan Kişisel Ajanda & Radar tarafından otomatik oluşturuldu. Bülten saatini ve ilgi alanlarını Mizan Radar üzerinden dilediğin zaman değiştirebilirsin.
    </div>
  </div>
</body>
</html>");

            return sb.ToString();
        }

        private static string KritikMailHtmlOlustur(Kullanici kullanici, List<RadarOgesi> kritikOgeler)
        {
            var ad = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(kullanici.AdSoyad) ? kullanici.KullaniciAdi : kullanici.AdSoyad);
            var sb = new StringBuilder();
            sb.Append($@"<!DOCTYPE html>
<html lang='tr'>
<body style='margin:0;padding:24px 12px;background:#121214;font-family:-apple-system,BlinkMacSystemFont,Segoe UI,Inter,sans-serif;color:#f4f4f5;'>
  <div style='max-width:620px;margin:0 auto;background:#1c1c20;border:1px solid #2e2e34;border-radius:14px;overflow:hidden;'>
    <div style='padding:22px 26px;border-bottom:1px solid #2e2e34;background:#18181b;'>
      <div style='font-size:12px;letter-spacing:0.08em;text-transform:uppercase;color:#34d399;'>MİZAN RADAR · KRİTİK FIRSAT UYARISI</div>
      <h1 style='margin:6px 0 4px;font-size:19px;font-weight:600;color:#f4f4f5;'>Merhaba {ad}, önemli gelişmeler yakalandı</h1>
      <div style='font-size:13px;color:#a1a1aa;'>Kritik önem eşiğin ({kullanici.RadarKritikEsik}/10) üzerindeki yeni öğeler:</div>
    </div>
    <div style='padding:18px 26px;'>");

            BolumYaz(sb, "⚡ Kritik Öncelikli Öğeler", kritikOgeler);

            sb.Append(@"
    </div>
    <div style='padding:14px 26px;border-top:1px solid #2e2e34;background:#18181b;font-size:12px;color:#71717a;text-align:center;'>
      Bu uyarı tek e-postada en fazla 5 kritik öğeyi birleştirir.
    </div>
  </div>
</body>
</html>");

            return sb.ToString();
        }

        private static void BolumYaz(StringBuilder sb, string baslik, List<RadarOgesi> liste)
        {
            if (liste.Count == 0) return;

            sb.Append($"<div style='margin-bottom:22px;'><div style='font-size:13px;font-weight:600;color:#e4e4e7;margin-bottom:10px;padding-bottom:6px;border-bottom:1px solid #2a2a30;'>{WebUtility.HtmlEncode(baslik)}</div>");

            foreach (var item in liste)
            {
                var puanRenk = item.OnemPuani >= 8 ? "#34d399" : item.OnemPuani >= 5 ? "#fbbf24" : "#a1a1aa";
                var linkEnc = WebUtility.HtmlEncode(item.Link);
                var baslikEnc = WebUtility.HtmlEncode(item.Baslik);
                var ozetEnc = WebUtility.HtmlEncode(item.Ozet ?? string.Empty);
                var kaynakEnc = WebUtility.HtmlEncode(item.Kaynak ?? "Kaynak");
                var nedenEnc = WebUtility.HtmlEncode(item.NedenOnemli ?? string.Empty);
                var sonTarihHtml = item.SonTarihTahmini.HasValue
                    ? $"<span style='display:inline-block;margin-left:6px;padding:2px 7px;border-radius:999px;background:#2e2515;color:#fbbf24;font-size:11px;'>Son tarih: {item.SonTarihTahmini.Value:dd.MM.yyyy}</span>"
                    : string.Empty;

                sb.Append($@"
      <div style='padding:12px 14px;margin-bottom:10px;background:#161619;border:1px solid #27272c;border-radius:10px;'>
        <div style='margin-bottom:6px;font-size:11px;color:#a1a1aa;'>
          <span style='display:inline-block;padding:2px 7px;border-radius:999px;background:#232328;color:{puanRenk};font-weight:600;margin-right:6px;'>{item.OnemPuani}/10</span>
          <span>{kaynakEnc}</span>
          {sonTarihHtml}
        </div>
        <a href='{linkEnc}' target='_blank' style='display:block;font-size:14.5px;font-weight:600;color:#f4f4f5;text-decoration:none;line-height:1.4;margin-bottom:5px;'>{baslikEnc} ↗</a>");

                if (!string.IsNullOrWhiteSpace(ozetEnc))
                {
                    sb.Append($"<div style='font-size:13px;color:#a1a1aa;line-height:1.5;'>{ozetEnc}</div>");
                }
                if (!string.IsNullOrWhiteSpace(nedenEnc))
                {
                    sb.Append($"<div style='margin-top:6px;font-size:11.5px;color:#34d399;'>✦ {nedenEnc}</div>");
                }

                sb.Append("</div>");
            }

            sb.Append("</div>");
        }
    }
}
