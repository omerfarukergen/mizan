namespace Mizan.Models.ViewModels
{
    public class AsistanYanitDto
    {
        public string YanitMetni { get; set; } = string.Empty;
        public List<OnerilenHarcamaDto> OnerilenHarcamalar { get; set; } = new();
        public List<OnerilenGorevDto> OnerilenGorevler { get; set; } = new();
    }

    public class OnerilenHarcamaDto
    {
        public string Baslik { get; set; } = string.Empty;
        public decimal Tutar { get; set; }
        public string IslemTuru { get; set; } = "Gider"; // "Gelir" veya "Gider"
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
