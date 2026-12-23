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
            bool degisiklikVar = false;

            foreach (var item in aktifler)
            {
                DateTime? hedefTarih = VadesiGelenTarih(item, bugun);
                if (!hedefTarih.HasValue)
                    continue;

                // Ek güvenlik: aynı dönem içinde TekrarEdenIslemId ile mükerrer kayıt kontrolü
                var donemBasi = item.Periyot switch
                {
                    "Haftalik" => bugun.AddDays(-6),
                    "Yillik" => new DateTime(hedefTarih.Value.Year, 1, 1),
                    _ => new DateTime(bugun.Year, bugun.Month, 1)
                };

                bool zatenVar = await _context.Harcamalar.AnyAsync(h =>
                    h.TekrarEdenIslemId == item.Id &&
                    h.Tarih >= donemBasi &&
                    h.Tarih <= bugun,
                    cancellationToken);

                // Yıllık kuralın ayı bu alandan okunur; geç işlense bile vade ayı kaymasın diye vade tarihi yazılır.
                item.SonIslenmeTarihi = item.Periyot == "Yillik" ? hedefTarih.Value : bugun;
                degisiklikVar = true;

                if (zatenVar)
                    continue;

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

                islenenSayi++;
            }

            if (degisiklikVar)
                await _context.SaveChangesAsync(cancellationToken);

            if (islenenSayi > 0)
            {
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
                var sonIslenme = islem.SonIslenmeTarihi?.Date;
                var ay = sonIslenme?.Month ?? bugun.Month;
                var vade = AydakiGun(bugun.Year, ay, islem.IslemGunu);
                if (vade >= bugun && (sonIslenme == null || vade.Year > sonIslenme.Value.Year))
                    return vade;

                return AydakiGun(Math.Max(bugun.Year, sonIslenme?.Year ?? bugun.Year) + 1, ay, islem.IslemGunu);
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

        /// <summary>
        /// Kuralın bugün itibarıyla işlenmesi gereken vade tarihini döner; bu dönem zaten işlendiyse
        /// veya günü henüz gelmediyse null döner.
        /// </summary>
        public static DateTime? VadesiGelenTarih(TekrarEdenIslem item, DateTime bugun)
        {
            bugun = bugun.Date;
            var son = item.SonIslenmeTarihi?.Date;

            if (item.Periyot == "Haftalik")
                return son.HasValue && (bugun - son.Value).TotalDays < 7 ? null : bugun;

            if (item.Periyot == "Yillik" && son.HasValue)
            {
                // Vade ayı son işlenme tarihinin ayıdır (ör. 20 Aralık'ta ödenen, 20 Ocak'ta değil ertesi 20 Aralık'ta işlenir).
                var vade = SonYillikVade(son.Value.Month, item.IslemGunu, bugun);
                return vade.Year > son.Value.Year ? vade : null;
            }

            if (item.Periyot != "Yillik" && son.HasValue && son.Value.Year == bugun.Year && son.Value.Month == bugun.Month)
                return null;

            var buAy = AydakiGun(bugun.Year, bugun.Month, item.IslemGunu);
            return bugun >= buAy ? buAy : null;
        }

        /// <summary>
        /// Yeni oluşturulan kural için SonIslenmeTarihi başlangıç değerini hesaplar.
        /// "Bu dönemki kaydı da şimdi işle" kapalıysa: günü geçmiş dönem atlanır, günü gelmemiş dönem vadesinde işlenir.
        /// </summary>
        public static DateTime? IlkIslenmeTarihi(string periyot, int islemGunu, DateTime islemTarihi, bool buDonemIsle, DateTime bugun)
        {
            bugun = bugun.Date;

            if (periyot == "Yillik")
            {
                var gecmisVade = SonYillikVade(islemTarihi.Month, islemGunu, bugun);
                return buDonemIsle && islemTarihi.Date > gecmisVade ? islemTarihi.Date : gecmisVade;
            }

            if (!buDonemIsle && periyot == "Aylik" && AydakiGun(bugun.Year, bugun.Month, islemGunu) > bugun)
                return null;

            return bugun;
        }

        private static DateTime SonYillikVade(int ay, int islemGunu, DateTime bugun)
        {
            var vade = AydakiGun(bugun.Year, ay, islemGunu);
            return vade > bugun ? AydakiGun(bugun.Year - 1, ay, islemGunu) : vade;
        }

        private static DateTime AydakiGun(int yil, int ay, int gun) =>
            new(yil, ay, Math.Min(Math.Clamp(gun, 1, 31), DateTime.DaysInMonth(yil, ay)));
    }
}
