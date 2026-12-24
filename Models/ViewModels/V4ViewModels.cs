namespace Mizan.Models.ViewModels
{
    public class EisenhowerMatrisViewModel
    {
        public List<Gorev> HemenYap { get; set; } = new();
        public List<Gorev> Planla { get; set; } = new();
        public List<Gorev> HizlicaHallet { get; set; } = new();
        public List<Gorev> Ertele { get; set; } = new();
    }
}
