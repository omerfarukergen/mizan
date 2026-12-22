namespace Mizan.Models.ViewModels
{
    public class AsistanYanitDto
    {
        // "Islem" (kayıt oluşturma / sohbet) | "Sorgu" (veritabanından okuma)
        public string NiyetTipi { get; set; } = "Islem";
        public string YanitMetni { get; set; } = string.Empty;
        public string Kaynak { get; set; } = "Yerel"; // "AI" veya "Yerel"
        public string? FallbackNedeni { get; set; }
        public List<AsistanIslemDto> Islemler { get; set; } = new();
        public AsistanSorguParamDto? SorguParam { get; set; }
        public AsistanSorguYanitDto? SorguYanit { get; set; }

        // Geriye dönük uyumluluk
        public List<OnerilenHarcamaDto> OnerilenHarcamalar { get; set; } = new();
        public List<OnerilenGorevDto> OnerilenGorevler { get; set; } = new();
    }

    public class AsistanSorguParamDto
    {
        // "HarcamaToplam" | "GelirToplam" | "Bakiye" | "GorevListe" | "NotAra" | "AliskanlikDurum" | "RadarOzet"
        public string SorguTipi { get; set; } = "Bakiye";
        public string? TarihBaslangic { get; set; } // yyyy-MM-dd
        public string? TarihBitis { get; set; }     // yyyy-MM-dd
        public int? KategoriId { get; set; }
        public string? AnahtarKelime { get; set; }
    }

    public class AsistanSorguYanitDto
    {
        public string SorguTipi { get; set; } = string.Empty;
        public string Baslik { get; set; } = string.Empty;
        public string OzetMetin { get; set; } = string.Empty;
        public string? AnaDeger { get; set; }
        public string? ParaBirimi { get; set; }
        public bool ParaDegeriMi { get; set; }
        public string IlgiliSayfaUrl { get; set; } = "/Ajanda/Index";
        public string IlgiliSayfaMetni { get; set; } = "Panele Git →";
        public List<SorguMetrikDto> Metrikler { get; set; } = new();
        public List<SorguOgeDto> Ogeler { get; set; } = new();
    }

    public class SorguMetrikDto
    {
        public string Etiket { get; set; } = string.Empty;
        public string Deger { get; set; } = string.Empty;
        public bool ParaMi { get; set; }
        public string? RenkSinif { get; set; } // "emerald" | "danger" | "amber" | null
    }

    public class SorguOgeDto
    {
        public string Baslik { get; set; } = string.Empty;
        public string? AltBilgi { get; set; }
        public string? Rozet { get; set; }
        public string? Url { get; set; }
        public bool HariciUrl { get; set; }
    }

    public class AsistanIslemDto
    {
        // "Harcama" | "Gelir" | "Gorev" | "Not" | "Aliskanlik" | "GelenKutusu"
        public string Tur { get; set; } = "Gorev";
        public string Baslik { get; set; } = string.Empty;
        public decimal? Tutar { get; set; }
        public int? KategoriId { get; set; }
        public string? KategoriAdi { get; set; }
        public string? Ikon { get; set; }
        public string? Tarih { get; set; } // yyyy-MM-dd
        public string? Saat { get; set; } // HH:mm
        public string? HatirlatmaZamani { get; set; } // yyyy-MM-ddTHH:mm
        public bool EmailHatirlatmaAktif { get; set; } = true;
        public string? Oncelik { get; set; } // "Dusuk" | "Orta" | "Yuksek"
        public string? NotIcerigi { get; set; }
        public bool? TekrarEdenMi { get; set; }
        public string? Periyot { get; set; } // "Aylik" | "Haftalik" | "Yillik"
        public string KisaAciklama { get; set; } = string.Empty;
    }

    public class OnerilenHarcamaDto
    {
        public string Baslik { get; set; } = string.Empty;
        public decimal Tutar { get; set; }
        public string IslemTuru { get; set; } = "Gider";
        public string TahminiKategori { get; set; } = "Diğer";
        public DateTime Tarih { get; set; } = DateTime.Today;
    }

    public class OnerilenGorevDto
    {
        public string Baslik { get; set; } = string.Empty;
        public DateTime? TahminiSonTarih { get; set; }
        public string Oncelik { get; set; } = "Orta";
    }
}
