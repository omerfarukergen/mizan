using Mizan.Services;

namespace Mizan.Models.ViewModels
{
    public class NotlarViewModel
    {
        public List<NotSatiri> Notlar { get; set; } = [];
        public List<(Kategori Kategori, int Sayi)> Kategoriler { get; set; } = [];
        public int ToplamSayi { get; set; }
        public int SabitSayisi { get; set; }

        public string? Arama { get; set; }
        public int? KategoriId { get; set; }
        public bool SadeceSabit { get; set; }

        public IEnumerable<IGrouping<string, NotSatiri>> Gruplar =>
            Notlar.GroupBy(n => n.Sabit ? "Sabitlenenler" : BicimHelper.GecmisGrubu(n.Tarih));
    }

    /// <summary>Listede görünen not; içeriğin yalnız başı okunur.</summary>
    public record NotSatiri(int Id, string Baslik, string? IcerikBasi, DateTime Tarih, bool Sabit, string? Kategori, string? KategoriRengi, string? Kapak);
}
