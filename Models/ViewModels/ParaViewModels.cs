namespace Mizan.Models.ViewModels
{
    /// <summary>Finans bölümünün ilk sayfası: seçilen ayın gideri ya da geliri ve genel durum.</summary>
    public class ParaOzetViewModel
    {
        public bool GelirMi { get; set; }
        public AyToplami Secili { get; set; } = null!;
        public List<AyToplami> Aylar { get; set; } = [];
        public List<KategoriToplami> Kategoriler { get; set; } = [];
        public List<Harcama> SonHareketler { get; set; } = [];
        public Harcama? EnBuyuk { get; set; }
        public int HarcamasizGun { get; set; }

        public AyToplami BuAy => Aylar[^1];
        public decimal? TasarrufHedefi { get; set; }
        public List<SabitOdeme> Sabitler { get; set; } = [];
        public List<FinansHedef> Hedefler { get; set; } = [];
        public List<Harcama> SikGiderler { get; set; } = [];
    }

    public record AyToplami(DateTime Ay, decimal Gelir, decimal Gider)
    {
        public decimal Kalan => Gelir - Gider;
    }

    public record KategoriToplami(Kategori? Kategori, decimal Tutar, decimal GecenAy);

    public record HareketFiltresi(string? IslemTuru, string? Arama, int? KategoriId, DateTime? Baslangic, DateTime? Bitis)
    {
        public bool Bos => IslemTuru == null && Arama == null && KategoriId == null && Baslangic == null && Bitis == null;
    }

    public class HareketlerViewModel
    {
        public HareketFiltresi Filtre { get; set; } = null!;
        public PagedListViewModel<Harcama> Kayitlar { get; set; } = new();
        public decimal Gelir { get; set; }
        public decimal Gider { get; set; }
        public List<Kategori> Kategoriler { get; set; } = [];
    }

    public record SabitOdeme(TekrarEdenIslem Islem, DateTime Sonraki);

    public class SabitOdemelerViewModel
    {
        public List<SabitOdeme> Odemeler { get; set; } = [];
        public decimal AylikGelir { get; set; }
        public decimal AylikGider { get; set; }
        public List<Kategori> Kategoriler { get; set; } = [];
    }

    public class ButceViewModel
    {
        public List<KategoriButcesi> Kategoriler { get; set; } = [];
        public List<Kategori> Kendi { get; set; } = [];
        public List<FinansHedef> Hedefler { get; set; } = [];
        public decimal? TasarrufHedefi { get; set; }
    }

    public record KategoriButcesi(Kategori Kategori, decimal? Limit, decimal Harcanan);
}
