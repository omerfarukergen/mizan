namespace Mizan.Models
{
    public class RadarSettings
    {
        public int TaramaAraligiDakika { get; set; } = 60;
        public int MaksOgePerKaynak { get; set; } = 8;
        public int MaksAnalizOgesi { get; set; } = 35;
        public int ManuelTaramaBeklemeDakika { get; set; } = 2;
        public RadarFeedsSettings Feeds { get; set; } = new();
    }

    public class RadarFeedsSettings
    {
        public List<string> Dunya { get; set; } = new();
        public List<string> Finans { get; set; } = new();
        public List<string> EgitimSertifikaTR { get; set; } = new();
        public List<string> EgitimSertifikaEN { get; set; } = new();
    }
}
