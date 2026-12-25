using System.Collections.Concurrent;
using System.Globalization;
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
                    Mesaj = "Tarama zaten sürüyor, birkaç saniye bekle."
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
                                Mesaj = $"Yeni taramaya {kalanSn} saniye var."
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
                        Mesaj = "Tarama bitti, yeni haber yok."
                    };
                }

                var analizEdilenler = await _analizService.AnalizEtAsync(kullaniciId, hamOgeler, aktifIlgiAlanlari, cancellationToken);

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
                if (kritikMailGonder && eklenecekler.Count > 0)
                {
                    await KritikBildirimVeMailIsleAsync(kullanici, cancellationToken);
                }

                var ozetMesaj = eklenecekler.Count > 0
                    ? $"{eklenecekler.Count} yeni haber eklendi."
                    : "Tarama bitti, yeni haber yok.";

                return new RadarTaramaSonucDto
                {
                    Basarili = true,
                    YeniEklenenSayisi = eklenecekler.Count,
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
                    ? ilkBaslik
                    : $"{ilkBaslik} ve {bildirilecekler.Count - 1} haber daha";

                _context.Bildirimler.Add(new Bildirim
                {
                    Baslik = "Radar'da önemli haber",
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
                ? kritikOgeler[0].Baslik
                : $"Radar'da {kritikOgeler.Count} önemli haber";

            var html = EpostaSablonu.Haberler(
                "Önemli haberler",
                $"Merhaba {kullanici.AdSoyad ?? kullanici.KullaniciAdi}, Radar bunları önemli buldu.",
                kritikOgeler,
                "Hangi haberlerin e-postayla geleceğini Radar'daki Bülten sayfasından değiştirebilirsin.");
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
                return (false, "Bülten göndermek için önce Hesap sayfasından e-posta adresini yaz.", 0);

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
                return (false, "Bültene koyacak haber bulunamadı. İnternet bağlantını kontrol edip yeniden dene.", 0);

            var simdi = DateTime.Now;
            var tarihMetin = simdi.ToString("d MMMM yyyy", TrCulture);
            var (slotBaslik, selamlama) = slotAdi switch
            {
                "Sabah" => ("Sabah bülteni", "Günaydın"),
                "Ogle" => ("Öğle bülteni", "İyi günler"),
                "Aksam" => ("Akşam bülteni", "İyi akşamlar"),
                _ => ("Radar bülteni", "Merhaba")
            };

            var konu = $"{slotBaslik}, {tarihMetin}{(testModu ? " (deneme)" : "")}";

            var html = EpostaSablonu.Haberler(
                slotBaslik,
                $"{selamlama} {kullanici.AdSoyad ?? kullanici.KullaniciAdi}, {tarihMetin} için {bultenOgeleri.Count} haber.",
                bultenOgeleri,
                "Bülten saatlerini ve konularını Radar'daki Bülten sayfasından değiştirebilirsin.");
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

            return (true, $"{bultenOgeleri.Count} haberlik bülten {kullanici.Email} adresine gönderildi.", bultenOgeleri.Count);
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
    }
}
