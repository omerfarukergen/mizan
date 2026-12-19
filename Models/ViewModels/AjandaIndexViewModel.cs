namespace Mizan.Models.ViewModels
{
    public class AjandaIndexViewModel
    {
        public DateTime Bugun { get; set; } = DateTime.Today;
        public string KullaniciAdSoyad { get; set; } = string.Empty;
        public List<AliskanlikBugunDto> BugununAliskanliklari { get; set; } = new();
        public List<OnemliGun> OnemliGunler { get; set; } = new();
        public List<YerImi> YerImleri { get; set; } = new();
        public GunSonuOzeti? BugununKapanisi { get; set; }
        public List<NotKaydi> SabitNotlar { get; set; } = new();
        public List<Gorev> BugunkuGorevler { get; set; } = new();
        public List<Harcama> SonHarcamalar { get; set; } = new();
        public List<AjandaMesaji> SonMesajlar { get; set; } = new();
        public int BekleyenGorevSayisi { get; set; }
        public decimal AylikToplamHarcama { get; set; }
        public int BugunkuOdakDakika { get; set; }
    }

    public class AliskanlikBugunDto
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string? Ikon { get; set; }
        public bool BugunTamamlandi { get; set; }
        public int GuncelSeri { get; set; }
    }
}
