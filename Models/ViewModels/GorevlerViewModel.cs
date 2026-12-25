namespace Mizan.Models.ViewModels
{
    public class GorevlerViewModel
    {
        public PagedListViewModel<Gorev> Isler { get; init; } = new();
        public List<GorevGrubu> Gruplar { get; init; } = [];

        public string? Arama { get; init; }
        public int? KategoriId { get; init; }
        public string? Oncelik { get; init; }
        public string? DurumFiltre { get; init; }

        public int AcikSayisi { get; init; }
        public int GecikenSayisi { get; init; }
        public int OnemliSayisi { get; init; }
        public int BitenSayisi { get; init; }
        public List<(Kategori Kategori, int Sayi)> Kategoriler { get; init; } = [];
    }

    public record GorevGrubu(string Ad, List<Gorev> Isler)
    {
        /// <summary>Verilen sırayı bozmadan güne göre ayırır; boş grup dönmez.</summary>
        public static List<GorevGrubu> Ayir(IEnumerable<Gorev> isler, DateTime bugun) =>
            isler.GroupBy(g => GrupAdi(g, bugun)).Select(x => new GorevGrubu(x.Key, x.ToList())).ToList();

        private static string GrupAdi(Gorev g, DateTime bugun)
        {
            if (g.TamamlandiMi) return "Bitenler";
            if (g.SonTarih is not { } son) return "Tarihsiz";
            return (son.Date - bugun).Days switch
            {
                < 0 => "Gecikenler",
                0 => "Bugün",
                1 => "Yarın",
                < 7 => "Bu hafta",
                _ => "Daha sonra"
            };
        }
    }

    public class EisenhowerMatrisViewModel
    {
        public List<Gorev> HemenYap { get; set; } = new();
        public List<Gorev> Planla { get; set; } = new();
        public List<Gorev> HizlicaHallet { get; set; } = new();
        public List<Gorev> Ertele { get; set; } = new();
    }
}
