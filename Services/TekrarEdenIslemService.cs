using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models;

namespace Mizan.Services
{
    public class TekrarEdenIslemService : ITekrarEdenIslemService
    {
        private readonly MizanDbContext _context;
        private readonly ILogger<TekrarEdenIslemService> _logger;

        public TekrarEdenIslemService(MizanDbContext context, ILogger<TekrarEdenIslemService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<int> GünüGelenleriIsleAsync(int? kullaniciId = null, CancellationToken cancellationToken = default)
        {
            var bugun = DateTime.Today;
            var sorgu = _context.TekrarEdenIslemler
                .Where(t => t.Durum == 1 && t.AktifMi);

            if (kullaniciId.HasValue)
            {
                sorgu = sorgu.Where(t => t.KullaniciId == kullaniciId.Value);
            }

            var aktifler = await sorgu.ToListAsync(cancellationToken);
            if (aktifler.Count == 0)
                return 0;

            int islenenSayi = 0;

            foreach (var item in aktifler)
            {
                bool buDonemIslendi = BuDonemIslendiMi(item, bugun);
                if (buDonemIslendi)
                    continue;

                DateTime? hedefTarih = IslenecekTarihiBul(item, bugun);
                if (!hedefTarih.HasValue)
                    continue;

                // Ek güvenlik: aynı dönem içinde TekrarEdenIslemId ile mükerrer kayıt kontrolü
                var donemBasi = item.Periyot switch
                {
                    "Haftalik" => bugun.AddDays(-6),
                    "Yillik" => new DateTime(bugun.Year, 1, 1),
                    _ => new DateTime(bugun.Year, bugun.Month, 1)
                };

                bool zatenVar = await _context.Harcamalar.AnyAsync(h =>
                    h.TekrarEdenIslemId == item.Id &&
                    h.Tarih >= donemBasi &&
                    h.Tarih <= bugun,
                    cancellationToken);

                if (zatenVar)
                {
                    item.SonIslenmeTarihi = bugun;
                    continue;
                }

                _context.Harcamalar.Add(new Harcama
                {
                    Baslik = item.Baslik,
                    Tutar = item.Tutar,
                    IslemTuru = item.IslemTuru,
                    Tarih = hedefTarih.Value,
                    KategoriId = item.KategoriId,
                    TekrarEdenIslemId = item.Id,
                    KullaniciId = item.KullaniciId,
                    Durum = 1
                });

                item.SonIslenmeTarihi = bugun;
                islenenSayi++;
            }

            if (islenenSayi > 0)
            {
                await _context.SaveChangesAsync(cancellationToken);
                _logger.LogInformation("{Sayi} adet tekrar eden işlem otomatik olarak işlendi.", islenenSayi);
            }

            return islenenSayi;
        }

        public DateTime SonrakiTarihiHesapla(TekrarEdenIslem islem, DateTime referansTarih)
        {
            var bugun = referansTarih.Date;

            if (islem.Periyot == "Haftalik")
            {
                if (islem.SonIslenmeTarihi.HasValue)
                {
                    var sonraki = islem.SonIslenmeTarihi.Value.Date.AddDays(7);
                    return sonraki < bugun ? bugun : sonraki;
                }
                return bugun;
            }

            if (islem.Periyot == "Yillik")
            {
                var gunBuYil = Math.Min(Math.Clamp(islem.IslemGunu, 1, 31), DateTime.DaysInMonth(bugun.Year, bugun.Month));
                var buYilTarih = new DateTime(bugun.Year, bugun.Month, gunBuYil);
                if (islem.SonIslenmeTarihi.HasValue && islem.SonIslenmeTarihi.Value.Year == bugun.Year)
                {
                    var sonrakiYil = bugun.Year + 1;
                    var gunSonraki = Math.Min(Math.Clamp(islem.IslemGunu, 1, 31), DateTime.DaysInMonth(sonrakiYil, bugun.Month));
                    return new DateTime(sonrakiYil, bugun.Month, gunSonraki);
                }
                return buYilTarih < bugun ? buYilTarih.AddYears(1) : buYilTarih;
            }

            // Aylik
            int gun = Math.Min(Math.Clamp(islem.IslemGunu, 1, 31), DateTime.DaysInMonth(bugun.Year, bugun.Month));
            var buAyTarih = new DateTime(bugun.Year, bugun.Month, gun);
            bool buAyIslendi = islem.SonIslenmeTarihi.HasValue &&
                               islem.SonIslenmeTarihi.Value.Year == bugun.Year &&
                               islem.SonIslenmeTarihi.Value.Month == bugun.Month;

            if (buAyIslendi || buAyTarih < bugun)
            {
                var gelecekAy = new DateTime(bugun.Year, bugun.Month, 1).AddMonths(1);
                int gelecekGun = Math.Min(Math.Clamp(islem.IslemGunu, 1, 31), DateTime.DaysInMonth(gelecekAy.Year, gelecekAy.Month));
                return new DateTime(gelecekAy.Year, gelecekAy.Month, gelecekGun);
            }

            return buAyTarih;
        }

        private static bool BuDonemIslendiMi(TekrarEdenIslem item, DateTime bugun)
        {
            if (!item.SonIslenmeTarihi.HasValue)
                return false;

            var son = item.SonIslenmeTarihi.Value.Date;
            return item.Periyot switch
            {
                "Haftalik" => (bugun - son).TotalDays < 7,
                "Yillik" => son.Year == bugun.Year,
                _ => son.Year == bugun.Year && son.Month == bugun.Month
            };
        }

        private static DateTime? IslenecekTarihiBul(TekrarEdenIslem item, DateTime bugun)
        {
            if (item.Periyot == "Haftalik")
            {
                return bugun;
            }

            int gecerliGun = Math.Min(Math.Clamp(item.IslemGunu, 1, 31), DateTime.DaysInMonth(bugun.Year, bugun.Month));
            if (bugun.Day >= gecerliGun)
            {
                return new DateTime(bugun.Year, bugun.Month, gecerliGun);
            }

            return null;
        }
    }
}
