namespace Mizan.Models.ViewModels
{
    public class AjandaIndexViewModel
    {
        public DateTime Bugun { get; set; } = DateTime.Today;
        public string KullaniciAdSoyad { get; set; } = string.Empty;
        public string ParaBirimi { get; set; } = "₺";
        public string Selamlama { get; set; } = "İyi günler";

        // 4 KPI Kartı
        public int BekleyenGorevSayisi { get; set; }
        public int BugunTamamlananGorev { get; set; }
        public int BugunToplamGorev { get; set; }
        public int BugunTamamlamaOrani => BugunToplamGorev > 0
            ? (int)Math.Round((double)BugunTamamlananGorev * 100 / BugunToplamGorev)
            : 0;

        public decimal BuAyGelir { get; set; }
        public decimal BuAyGider { get; set; }
        public decimal NetBakiye => BuAyGelir - BuAyGider;
        public decimal SabitKalanButce { get; set; }
        public decimal AylikToplamHarcama { get; set; }

        public int BugunkuOdakDakika { get; set; }

        public int EnYuksekAliskanlikSerisi { get; set; }
        public int BugunTamamlananAliskanlik { get; set; }
        public int ToplamAliskanlik { get; set; }

        // Bento Grid Modülleri
        public List<AliskanlikBugunDto> BugununAliskanliklari { get; set; } = new();
        public List<OnemliGun> OnemliGunler { get; set; } = new();
        public List<YerImi> YerImleri { get; set; } = new();
        public List<TekrarEdenIslemKartDto> YaklasanSabitler { get; set; } = new();
        public GunSonuOzeti? BugununKapanisi { get; set; }
        public List<NotKaydi> SabitNotlar { get; set; } = new();
        public List<Gorev> BugunkuGorevler { get; set; } = new();
        public List<Harcama> SonHarcamalar { get; set; } = new();
        public List<AjandaMesaji> SonMesajlar { get; set; } = new();
        public List<RadarOgesi> RadarOneCikanlar { get; set; } = new();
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
