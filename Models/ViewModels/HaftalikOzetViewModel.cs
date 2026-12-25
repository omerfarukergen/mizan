namespace Mizan.Models.ViewModels
{
    /// <summary>Bugünle biten yedi gün ve ondan önceki yedi günle farkı.</summary>
    public class HaftalikOzetViewModel
    {
        public DateTime Bugun { get; set; }
        public DateTime IlkGun => Bugun.AddDays(-6);

        public List<GunOdagi> Odak { get; set; } = [];
        public int OdakToplam => Odak.Sum(o => o.Dakika);
        public int OncekiOdak { get; set; }
        public int OturumSayisi { get; set; }
        public int EnUzunOturum { get; set; }
        public List<IsOdagi> OdakIsleri { get; set; } = [];

        public decimal Harcama => Kategoriler.Sum(k => k.Tutar);
        public decimal OncekiHarcama { get; set; }
        public List<HaftaKategorisi> Kategoriler { get; set; } = [];

        /// <summary>Tarihi bu yedi güne düşen işler; tarihsiz işler sayılmaz.</summary>
        public int IsSayisi { get; set; }
        public int BitenIs => IsSayisi - AcikIsler.Count;
        public List<Gorev> AcikIsler { get; set; } = [];

        public List<AliskanlikHaftasi> Aliskanliklar { get; set; } = [];

        // Bütün kayıtlardan çıkan alışkanlıklar; kayıt yoksa boş kalır
        public int? OdakSaati { get; set; }
        public DayOfWeek? HarcamaGunu { get; set; }
        public string? GunSonuModu { get; set; }
    }

    public record GunOdagi(DateTime Gun, int Dakika);
    public record IsOdagi(string Ad, int Dakika, int Oturum);
    public record HaftaKategorisi(Kategori? Kategori, decimal Tutar);
    public record AliskanlikHaftasi(string Ad, List<bool> Gunler);
}
