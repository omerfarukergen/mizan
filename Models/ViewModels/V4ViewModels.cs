namespace Mizan.Models.ViewModels
{
    public class KategoriDagilimSatirDto
    {
        public string KategoriAdi { get; set; } = string.Empty;
        public string Ikon { get; set; } = "🏷️";
        public string Renk { get; set; } = "#71717a";
        public int IslemAdedi { get; set; }
        public decimal BuAyTutar { get; set; }
        public decimal GecenAyTutar { get; set; }
        public int PayYuzde { get; set; }
        public int? DegisimYuzde { get; set; } // null -> Yeni
    }

    public class SikHarcamaDto
    {
        public string Baslik { get; set; } = string.Empty;
        public int? KategoriId { get; set; }
        public decimal SonTutar { get; set; }
        public string Ikon { get; set; } = "🏷️";
        public int Frekans { get; set; }
    }

    public class HarcamaIsiGunDto
    {
        public DateTime Tarih { get; set; }
        public decimal ToplamGider { get; set; }
        public string Seviye { get; set; } = "future"; // "zero", "low", "high", "future"
    }

    public class EisenhowerMatrisViewModel
    {
        public List<Gorev> HemenYap { get; set; } = new();
        public List<Gorev> Planla { get; set; } = new();
        public List<Gorev> HizlicaHallet { get; set; } = new();
        public List<Gorev> Ertele { get; set; } = new();
    }
}
