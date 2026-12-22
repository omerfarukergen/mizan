namespace Mizan.Models.ViewModels
{
    public class FinansIndexViewModel
    {
        public string AktifSekme { get; set; } = "islemler"; // "islemler", "tekrar", "butce"

        // Üst özet şeridi
        public string ParaBirimi { get; set; } = "₺";
        public decimal BuAyGelir { get; set; }
        public decimal BuAyGider { get; set; }
        public decimal NetBakiye => BuAyGelir - BuAyGider;
        public decimal? AylikTasarrufHedefi { get; set; }
        public int TasarrufOraniYuzde => BuAyGelir > 0
            ? (int)Math.Round(Math.Max(0, NetBakiye) * 100m / BuAyGelir)
            : 0;

        // 1. Sekme: İşlemler
        public PagedListViewModel<Harcama> Islemler { get; set; } = new();
        public decimal FiltrelenenToplam { get; set; }

        // 2. Sekme: Tekrar Edenler
        public List<TekrarEdenIslemKartDto> TekrarEdenler { get; set; } = new();
        public decimal SabitAylikGelir { get; set; }
        public decimal SabitAylikGider { get; set; }
        public decimal NetHarcanabilir => SabitAylikGelir - SabitAylikGider;
        public List<Kategori> TumFinansKategorileri { get; set; } = new();

        // 3. Sekme: Bütçe & Hedefler
        public List<KategoriButceDurumDto> KategoriButceleri { get; set; } = new();
        public List<FinansHedef> Hedefler { get; set; } = new();

        // V4 & V5: Donut + Kıyaslamalı Tablo, 6 Ay Bar Grafik, En Büyük 3 Harcama, Sık Harcamalar, Isı Haritası
        public List<KategoriDagilimSatirDto> KategoriDagilimTablosu { get; set; } = new();
        public List<AylikNakitAkisDto> Son6AyVerisi { get; set; } = new();
        public List<Harcama> EnBuyuk3Harcama { get; set; } = new();
        public List<SikHarcamaDto> SikHarcamalar { get; set; } = new();
        public List<HarcamaIsiGunDto> SifirHarcamaHaritasi { get; set; } = new();
        public int SifirHarcamaGunSayisi { get; set; }
    }

    public class AylikNakitAkisDto
    {
        public string AyEtiketi { get; set; } = string.Empty;
        public decimal Gelir { get; set; }
        public decimal Gider { get; set; }
    }

    public class TekrarEdenIslemKartDto
    {
        public TekrarEdenIslem Islem { get; set; } = null!;
        public int KalanGun { get; set; }
        public DateTime SonrakiTarih { get; set; }
    }

    public class KategoriButceDurumDto
    {
        public int KategoriId { get; set; }
        public string KategoriAdi { get; set; } = string.Empty;
        public decimal? AylikLimit { get; set; }
        public decimal BuAyHarcanan { get; set; }
        public int Yuzde => AylikLimit.HasValue && AylikLimit.Value > 0
            ? (int)Math.Round(BuAyHarcanan * 100m / AylikLimit.Value)
            : 0;
    }

    public class CopKutusuViewModel
    {
        public List<NotKaydi> SilinenNotlar { get; set; } = new();
        public List<Gorev> SilinenGorevler { get; set; } = new();
        public List<Harcama> SilinenIslemler { get; set; } = new();
        public int ToplamSayi => SilinenNotlar.Count + SilinenGorevler.Count + SilinenIslemler.Count;
    }
}
