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
                var vadeler = VadesiGelenTarihler(item, bugun);
                if (vadeler.Count == 0)
                    continue;

                foreach (var vade in vadeler)
                {
                    // Ek güvenlik: aynı dönem içinde TekrarEdenIslemId ile mükerrer kayıt kontrolü
                    var (donemBasi, donemSonu) = item.Periyot switch
                    {
                        "Haftalik" => (vade.AddDays(-6), vade.AddDays(1)),
                        "Yillik" => (new DateTime(vade.Year, 1, 1), new DateTime(vade.Year + 1, 1, 1)),
                        _ => (new DateTime(vade.Year, vade.Month, 1), new DateTime(vade.Year, vade.Month, 1).AddMonths(1))
                    };

                    if (await _context.Harcamalar.AnyAsync(h =>
                        h.TekrarEdenIslemId == item.Id && h.Tarih >= donemBasi && h.Tarih < donemSonu, cancellationToken))
                        continue;

                    _context.Harcamalar.Add(new Harcama
                    {
                        Baslik = item.Baslik,
                        Tutar = item.Tutar,
                        IslemTuru = item.IslemTuru,
                        Tarih = vade,
                        KategoriId = item.KategoriId,
                        TekrarEdenIslemId = item.Id,
                        KullaniciId = item.KullaniciId,
                        Durum = 1
                    });

                    islenenSayi++;
                }

                // Bugün değil son vade yazılır: geç açılışta içinde bulunulan dönem işlenmiş sayılmasın.
                item.SonIslenmeTarihi = vadeler[^1];
                degisiklikVar = true;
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
        /// Son işlenmeden bugüne kadar vadesi gelen bütün tarihleri eskiden yeniye döner.
        /// Uygulama uzun süre açılmadıysa kaçan dönemler de listededir.
        /// </summary>
        public static List<DateTime> VadesiGelenTarihler(TekrarEdenIslem item, DateTime bugun)
        {
            bugun = bugun.Date;
            var son = item.SonIslenmeTarihi?.Date;
            var vadeler = new List<DateTime>();

            if (item.Periyot == "Haftalik")
            {
                for (var vade = son?.AddDays(7) ?? bugun; vade <= bugun; vade = vade.AddDays(7))
                    vadeler.Add(vade);
                return vadeler;
            }

            if (item.Periyot == "Yillik" && son.HasValue)
            {
                // Vade ayı son işlenme tarihinin ayıdır (ör. 20 Aralık'ta ödenen, 20 Ocak'ta değil ertesi 20 Aralık'ta işlenir).
                for (var yil = son.Value.Year + 1; yil <= bugun.Year; yil++)
                {
                    var vade = AydakiGun(yil, son.Value.Month, item.IslemGunu);
                    if (vade <= bugun) vadeler.Add(vade);
                }
                return vadeler;
            }

            var buAy = new DateTime(bugun.Year, bugun.Month, 1);
            for (var ay = son.HasValue ? new DateTime(son.Value.Year, son.Value.Month, 1).AddMonths(1) : buAy; ay <= buAy; ay = ay.AddMonths(1))
            {
                var vade = AydakiGun(ay.Year, ay.Month, item.IslemGunu);
                if (vade <= bugun) vadeler.Add(vade);
            }
            return vadeler;
        }

        /// <summary>Kuralın verilen aralığa düşen, henüz işlenmemiş vadeleri. İki uç da dahildir.</summary>
        public static IEnumerable<DateTime> GelecekVadeler(TekrarEdenIslem item, DateTime bas, DateTime son)
        {
            var islenen = item.SonIslenmeTarihi?.Date;

            if (item.Periyot == "Haftalik")
            {
                for (var vade = islenen?.AddDays(7) ?? bas.Date; vade <= son; vade = vade.AddDays(7))
                    if (vade >= bas) yield return vade;
                yield break;
            }

            var yillik = item.Periyot == "Yillik";
            var adim = yillik ? 12 : 1;
            var ilk = islenen.HasValue
                ? new DateTime(islenen.Value.Year, islenen.Value.Month, 1).AddMonths(adim)
                : new DateTime(bas.Year, bas.Month, 1);

            for (var ay = ilk; ay <= son; ay = ay.AddMonths(adim))
            {
                var vade = AydakiGun(ay.Year, ay.Month, item.IslemGunu);
                if (vade >= bas && vade <= son) yield return vade;
            }
        }

        /// <summary>Verilen vadeden bir önceki dönemin vadesi.</summary>
        public static DateTime OncekiVade(TekrarEdenIslem item, DateTime vade)
        {
            if (item.Periyot == "Haftalik") return vade.AddDays(-7);
            var ay = new DateTime(vade.Year, vade.Month, 1).AddMonths(item.Periyot == "Yillik" ? -12 : -1);
            return AydakiGun(ay.Year, ay.Month, item.IslemGunu);
        }

        /// <summary>
        /// Duraklatılmış kural yeniden açılınca, kapalı kaldığı eski dönemler sonradan kaydedilmesin diye
        /// yalnızca en son vadeyi bırakır.
        /// </summary>
        public static DateTime? DevamTarihi(TekrarEdenIslem item, DateTime bugun)
        {
            var vadeler = VadesiGelenTarihler(item, bugun);
            return vadeler.Count > 1 ? vadeler[^2] : item.SonIslenmeTarihi;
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

            // Günü bu ay içinde gelecek kural: geçen ay işlenmiş sayılır, böylece uygulama gelecek ay açılsa da bu ayın kaydı atlanmaz.
            if (!buDonemIsle && periyot == "Aylik" && AydakiGun(bugun.Year, bugun.Month, islemGunu) > bugun)
                return new DateTime(bugun.Year, bugun.Month, 1).AddDays(-1);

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
