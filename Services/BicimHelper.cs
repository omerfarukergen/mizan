using System.Globalization;

namespace Mizan.Services
{
    /// <summary>Ekranda geçen tarih ve tutarların Türkçe yazımı.</summary>
    public static class BicimHelper
    {
        public static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

        public static string Para(decimal tutar, string paraBirimi) =>
            $"{Math.Abs(tutar).ToString(tutar == Math.Truncate(tutar) ? "N0" : "N2", Tr)} {paraBirimi}";

        public static string IsaretliPara(decimal tutar, string paraBirimi) =>
            (tutar < 0 ? "−" : "+") + Para(tutar, paraBirimi);

        /// <summary>"6 Ocak'a", "3 Eylül'e"</summary>
        public static string GuneKadar(DateTime tarih) =>
            tarih.ToString("d MMMM", Tr) + (tarih.Month is 9 or 10 ? "’e" : "’a");
    }
}
