namespace Mizan.Models.ViewModels
{
    public class GununOzetiViewModel
    {
        public int BekleyenGorevSayisi { get; set; }
        public decimal AylikGelir { get; set; }
        public decimal AylikGider { get; set; }
        public decimal NetBakiye => AylikGelir - AylikGider;
        public int BugunkuOdakDakika { get; set; }
        public string ParaBirimi { get; set; } = "₺";
    }
}
