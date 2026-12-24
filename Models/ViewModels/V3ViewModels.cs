namespace Mizan.Models.ViewModels
{
    public class CopKutusuViewModel
    {
        public List<NotKaydi> SilinenNotlar { get; set; } = new();
        public List<Gorev> SilinenGorevler { get; set; } = new();
        public List<Harcama> SilinenIslemler { get; set; } = new();
        public int ToplamSayi => SilinenNotlar.Count + SilinenGorevler.Count + SilinenIslemler.Count;
    }
}
