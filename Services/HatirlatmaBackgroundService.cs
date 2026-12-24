using System.Globalization;
using System.Net;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models;

namespace Mizan.Services
{
    public class HatirlatmaBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<HatirlatmaBackgroundService> _logger;
        private DateTime? _sonSaatlikKontrol;

        // E-postası gidemeyen hatırlatmalar: 30 dakikada bir yeniden denenir, hatırlatma zamanından 24 saat sonra bırakılır.
        // Zaman anahtarın parçası olduğu için kullanıcı hatırlatmayı ertelerse yeni zaman hemen denenir.
        private static readonly TimeSpan YenidenDenemeAraligi = TimeSpan.FromMinutes(30);
        private static readonly TimeSpan DenemeSuresi = TimeSpan.FromHours(24);
        private readonly Dictionary<(int GorevId, DateTime Zaman), DateTime> _basarisizDenemeler = new();

        public HatirlatmaBackgroundService(
            IServiceScopeFactory scopeFactory,
            ILogger<HatirlatmaBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Mizan Hatırlatma Arka Plan Servisi başlatıldı.");

            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(60));

            // İlk kontrolü kısa bir gecikmeyle hemen yap, sonra her 60 saniyede bir görev hatırlatmalarını kontrol et
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                await HatirlatmalariKontrolEtAsync(stoppingToken);

                while (await timer.WaitForNextTickAsync(stoppingToken))
                {
                    await HatirlatmalariKontrolEtAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Mizan Hatırlatma Arka Plan Servisi durduruldu.");
            }
        }

        private async Task HatirlatmalariKontrolEtAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<MizanDbContext>();
                var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
                var simdi = DateTime.Now;

                // Tekrar eden işlemler ve aylık bütçe bildirimleri ilk döngüde ve sonrasında saatte 1 kez çalışır
                if (_sonSaatlikKontrol == null || (simdi - _sonSaatlikKontrol.Value) >= TimeSpan.FromHours(1))
                {
                    var tekrarService = scope.ServiceProvider.GetRequiredService<ITekrarEdenIslemService>();
                    await tekrarService.GünüGelenleriIsleAsync(null, cancellationToken);
                    await FinansBildirimleriniKontrolEtAsync(db, tekrarService, cancellationToken);
                    _sonSaatlikKontrol = simdi;
                    _logger.LogInformation("Saatlik tekrar eden işlem ve bütçe bildirimi kontrolü tamamlandı.");
                }

                // 60 saniyelik döngüde YALNIZCA zamanı gelen görev hatırlatmaları kontrol edilir
                await GorevHatirlatmalariniIsleAsync(db, emailService, simdi, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Hatırlatma kontrolü sırasında beklenmeyen bir hata oluştu.");
            }
        }

        internal async Task GorevHatirlatmalariniIsleAsync(
            MizanDbContext db,
            IEmailService emailService,
            DateTime simdi,
            CancellationToken cancellationToken)
        {
            var bekleyenler = await db.Gorevler
                .Include(g => g.Kullanici)
                .Where(g => g.Durum == 1
                    && !g.TamamlandiMi
                    && !g.MailGonderildiMi
                    && g.HatirlatmaZamani != null
                    && g.HatirlatmaZamani <= simdi)
                .ToListAsync(cancellationToken);

            bekleyenler.RemoveAll(g => DenemeBeklemede(g, simdi));

            if (bekleyenler.Count == 0)
                return;

            var tr = new CultureInfo("tr-TR");
            int gonderilenMailSayisi = 0;

            foreach (var gorev in bekleyenler)
            {
                // Uygulama içi bildirim (SMTP/e-posta kapalı olsa bile her zaman oluşturulur)
                var bildirimBaslik = $"Hatırlatma: {gorev.Baslik}";
                bool bildirimVar = await db.Bildirimler.AnyAsync(b =>
                    b.KullaniciId == gorev.KullaniciId &&
                    b.Tur == "Hatirlatma" &&
                    b.Baslik == bildirimBaslik &&
                    b.OlusturmaTarihi >= gorev.HatirlatmaZamani,
                    cancellationToken);

                if (!bildirimVar)
                {
                    db.Bildirimler.Add(new Bildirim
                    {
                        Baslik = bildirimBaslik,
                        Mesaj = string.IsNullOrWhiteSpace(gorev.Aciklama)
                            ? "Planladığın görevin hatırlatma zamanı geldi."
                            : gorev.Aciklama,
                        Tur = "Hatirlatma",
                        OkunduMu = false,
                        OlusturmaTarihi = simdi,
                        IlgiliUrl = $"/Gorev/Duzenle/{gorev.Id}",
                        KullaniciId = gorev.KullaniciId
                    });
                }

                // E-posta kapalı ya da ayarsızsa uygulama içi bildirim yeterlidir; görev sürekli yeniden denenmesin
                if (!emailService.AyarliMi || gorev.Kullanici != null && !gorev.Kullanici.EmailHatirlatmaAktif)
                {
                    gorev.MailGonderildiMi = true;
                    continue;
                }

                var kullaniciEmail = gorev.Kullanici?.Email;
                if (string.IsNullOrWhiteSpace(kullaniciEmail))
                {
                    _logger.LogInformation(
                        "Görev #{GorevId} için hatırlatma zamanı geldi ancak kullanıcının e-posta adresi tanımlı değil.",
                        gorev.Id);
                    gorev.MailGonderildiMi = true;
                    continue;
                }

                var adSoyad = WebUtility.HtmlEncode(gorev.Kullanici?.AdSoyad ?? gorev.Kullanici?.KullaniciAdi ?? "Kullanıcı");
                var baslik = WebUtility.HtmlEncode(gorev.Baslik);
                var aciklama = string.IsNullOrWhiteSpace(gorev.Aciklama)
                    ? "Açıklama eklenmemiş."
                    : WebUtility.HtmlEncode(gorev.Aciklama);
                var sonTarihMetni = gorev.SonTarih.HasValue
                    ? gorev.SonTarih.Value.ToString("dd MMMM yyyy", tr)
                    : "Belirtilmedi";

                var htmlBody = $@"
<div style=""background:#121214;color:#f4f4f5;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',sans-serif;padding:32px;border-radius:12px;max-width:520px;margin:0 auto;border:1px solid #27272a;"">
  <div style=""font-size:13px;color:#a1a1aa;letter-spacing:0.06em;text-transform:uppercase;margin-bottom:8px;"">Mizan Hatırlatıcı</div>
  <h2 style=""margin:0 0 12px;font-size:20px;font-weight:600;color:#f4f4f5;"">{baslik}</h2>
  <p style=""margin:0 0 18px;font-size:14px;color:#a1a1aa;line-height:1.6;"">Merhaba {adSoyad}, planladığın görevin hatırlatma zamanı geldi.</p>
  <div style=""background:#1c1c20;border:1px solid #2e2e33;border-radius:10px;padding:16px;margin-bottom:18px;"">
    <div style=""font-size:13.5px;color:#f4f4f5;margin-bottom:8px;"">{aciklama}</div>
    <div style=""font-size:12.5px;color:#71717a;"">Son Tarih: <strong style=""color:#fbbf24;"">{sonTarihMetni}</strong> · Öncelik: {gorev.Oncelik}</div>
  </div>
  <div style=""font-size:12px;color:#71717a;"">Sadece 15 dakikalık küçük bir adımla başlayabilirsin — Mizan.</div>
</div>";

                var basarili = await emailService.SendEmailAsync(
                    kullaniciEmail,
                    $"Mizan Hatırlatma: {gorev.Baslik}",
                    htmlBody,
                    cancellationToken);

                if (basarili)
                {
                    gorev.MailGonderildiMi = true;
                    gonderilenMailSayisi++;
                    _basarisizDenemeler.Remove((gorev.Id, gorev.HatirlatmaZamani!.Value));
                }
                else
                {
                    _basarisizDenemeler[(gorev.Id, gorev.HatirlatmaZamani!.Value)] = simdi;
                    _logger.LogWarning("Görev #{GorevId} hatırlatma e-postası gönderilemedi.", gorev.Id);
                }
            }

            await db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation(
                "Hatırlatma kontrolü tamamlandı: {KontrolSayisi} görev işlendi, {MailSayisi} e-posta gönderildi.",
                bekleyenler.Count, gonderilenMailSayisi);
        }

        private bool DenemeBeklemede(Gorev gorev, DateTime simdi)
        {
            var zaman = gorev.HatirlatmaZamani!.Value;
            return _basarisizDenemeler.TryGetValue((gorev.Id, zaman), out var sonDeneme)
                && (simdi - zaman > DenemeSuresi || simdi - sonDeneme < YenidenDenemeAraligi);
        }

        internal static async Task FinansBildirimleriniKontrolEtAsync(
            MizanDbContext db,
            ITekrarEdenIslemService tekrarService,
            CancellationToken cancellationToken)
        {
            var bugun = DateTime.Today;
            var ayBasi = new DateTime(bugun.Year, bugun.Month, 1);
            var sonrakiAyBasi = ayBasi.AddMonths(1);
            bool degisiklikVar = false;

            var paraBirimleri = await db.Kullanicilar
                .AsNoTracking()
                .ToDictionaryAsync(k => k.Id, k => k.ParaBirimi, cancellationToken);
            string Birim(int kullaniciId) =>
                paraBirimleri.TryGetValue(kullaniciId, out var pb) && !string.IsNullOrWhiteSpace(pb) ? pb : "₺";

            // 1. 3 gün içinde günü gelecek tekrar eden ödemeler
            var tekrarEdenler = await db.TekrarEdenIslemler
                .AsNoTracking()
                .Where(t => t.Durum == 1 && t.AktifMi && t.IslemTuru != "Gelir")
                .ToListAsync(cancellationToken);

            foreach (var t in tekrarEdenler)
            {
                var sonrakiTarih = tekrarService.SonrakiTarihiHesapla(t, bugun);
                var kalanGun = (sonrakiTarih - bugun).Days;
                if (kalanGun >= 0 && kalanGun <= 3)
                {
                    var baslik = $"Yaklaşan Ödeme: {t.Baslik}";
                    bool mevcut = await db.Bildirimler.AnyAsync(b =>
                        b.KullaniciId == t.KullaniciId &&
                        b.Tur == "TekrarEden" &&
                        b.Baslik == baslik &&
                        b.OlusturmaTarihi >= ayBasi,
                        cancellationToken);

                    if (!mevcut)
                    {
                        var gunMetin = kalanGun == 0 ? "bugün" : $"{kalanGun} gün içinde";
                        db.Bildirimler.Add(new Bildirim
                        {
                            Baslik = baslik,
                            Mesaj = $"{t.Tutar:N0} {Birim(t.KullaniciId)} tutarındaki sabit ödemen {gunMetin} gerçekleşecek.",
                            Tur = "TekrarEden",
                            OkunduMu = false,
                            OlusturmaTarihi = DateTime.Now,
                            IlgiliUrl = "/Harcama/Index?tab=tekrar",
                            KullaniciId = t.KullaniciId
                        });
                        degisiklikVar = true;
                    }
                }
            }

            // 2. %80'i aşan aylık kategori bütçe limitleri
            var katMap = await db.Kategoriler
                .AsNoTracking()
                .Where(k => k.Tur == "Harcama" && k.Durum == 1)
                .ToDictionaryAsync(k => k.Id, cancellationToken);

            // Kişisel limit varsa kategorinin varsayılan limitinin yerine geçer
            var kisiselLimitler = await db.KullaniciButceLimitleri
                .AsNoTracking()
                .ToDictionaryAsync(b => (b.KullaniciId, b.KategoriId), b => b.AylikLimit, cancellationToken);

            if (kisiselLimitler.Values.Any(l => l > 0) || katMap.Values.Any(k => k.AylikButceLimiti > 0))
            {
                var giderGruplari = await db.Harcamalar
                    .AsNoTracking()
                    .Where(h => h.Durum == 1 && h.IslemTuru != "Gelir" && h.KategoriId != null && h.Tarih >= ayBasi && h.Tarih < sonrakiAyBasi)
                    .GroupBy(h => new { h.KullaniciId, KategoriId = h.KategoriId!.Value })
                    .Select(g => new { g.Key.KullaniciId, g.Key.KategoriId, Toplam = g.Sum(x => x.Tutar) })
                    .ToListAsync(cancellationToken);

                foreach (var g in giderGruplari)
                {
                    if (!katMap.TryGetValue(g.KategoriId, out var kat)) continue;

                    var limit = kisiselLimitler.TryGetValue((g.KullaniciId, g.KategoriId), out var kisisel)
                        ? kisisel
                        : kat.AylikButceLimiti;
                    if (!(limit > 0)) continue;

                    var oran = (int)Math.Round(g.Toplam * 100m / limit.Value);
                    if (oran >= 80)
                    {
                        var baslik = $"Bütçe Uyarısı: {kat.KategoriAdi}";
                        bool mevcut = await db.Bildirimler.AnyAsync(b =>
                            b.KullaniciId == g.KullaniciId &&
                            b.Tur == "Butce" &&
                            b.Baslik == baslik &&
                            b.OlusturmaTarihi >= ayBasi,
                            cancellationToken);

                        if (!mevcut)
                        {
                            db.Bildirimler.Add(new Bildirim
                            {
                                Baslik = baslik,
                                Mesaj = $"{kat.KategoriAdi} harcamaların aylık limitin %{oran} seviyesine ulaştı ({g.Toplam:N0} / {limit.Value:N0} {Birim(g.KullaniciId)}).",
                                Tur = "Butce",
                                OkunduMu = false,
                                OlusturmaTarihi = DateTime.Now,
                                IlgiliUrl = "/Harcama/Index?tab=butce",
                                KullaniciId = g.KullaniciId
                            });
                            degisiklikVar = true;
                        }
                    }
                }
            }

            if (degisiklikVar)
            {
                await db.SaveChangesAsync(cancellationToken);
            }
        }
    }
}
