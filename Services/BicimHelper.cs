using System.Globalization;
using System.Security.Claims;
using System.Text.RegularExpressions;

namespace Mizan.Services
{
    /// <summary>Ekranda geçen tarih ve tutarların Türkçe yazımı.</summary>
    public static class BicimHelper
    {
        public static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

        public static string ParaBirimi(this ClaimsPrincipal kullanici) => kullanici.FindFirstValue("ParaBirimi") ?? "₺";

        public static string Para(decimal tutar, string paraBirimi) =>
            $"{Math.Abs(tutar).ToString(tutar == Math.Truncate(tutar) ? "N0" : "N2", Tr)} {paraBirimi}";

        public static string IsaretliPara(decimal tutar, string paraBirimi) =>
            (tutar < 0 ? "−" : "+") + Para(tutar, paraBirimi);

        /// <summary>"25 dk", "2 sa", "4 sa 10 dk"</summary>
        public static string Sure(int dakika) =>
            dakika < 60 ? $"{dakika} dk" : dakika % 60 == 0 ? $"{dakika / 60} sa" : $"{dakika / 60} sa {dakika % 60} dk";

        /// <summary>"6 Ocak'a", "3 Eylül'e"</summary>
        public static string GuneKadar(DateTime tarih) =>
            tarih.ToString("d MMMM", Tr) + (tarih.Month is 9 or 10 ? "’e" : "’a");

        /// <summary>"Aralıkta", "Eylülde"</summary>
        public static string AyIcinde(DateTime ay) =>
            ay.ToString("MMMM", Tr) + (ay.Month switch { 9 or 10 => "de", 4 or 6 or 7 or 11 => "da", _ => "ta" });

        /// <summary>"25’i", "6’sı", "3’ü"</summary>
        public static string AyinGunu(int gun) => gun + "’" + (gun switch
        {
            20 => "si",
            10 or 30 => "u",
            _ => (gun % 10) switch { 1 or 5 or 8 => "i", 2 or 7 => "si", 3 or 4 => "ü", 6 => "sı", _ => "u" }
        });

        /// <summary>"Bugün", "Yarın", "13 gün sonra"</summary>
        public static string GunSonra(DateTime tarih) => (tarih.Date - DateTime.Today).Days switch { <= 0 => "bugün", 1 => "yarın", var n => $"{n} gün sonra" };

        /// <summary>"14:32", "Dün", "Salı", "6 Aralık", "6 Aralık 2025"</summary>
        public static string KisaTarih(DateTime tarih) => (DateTime.Today - tarih.Date).Days switch
        {
            <= 0 => tarih.ToString("HH:mm"),
            1 => "Dün",
            < 7 => tarih.ToString("dddd", Tr),
            _ => tarih.ToString(tarih.Year == DateTime.Today.Year ? "d MMMM" : "d MMMM yyyy", Tr)
        };

        /// <summary>Cümle içinde: "az önce", "12 dk önce", "3 saat önce", "dün", "salı", "13 Aralık"</summary>
        public static string NeZaman(DateTime an) => (DateTime.Now - an) switch
        {
            { TotalMinutes: < 2 } => "az önce",
            { TotalHours: < 1 } f => $"{(int)f.TotalMinutes} dk önce",
            { TotalHours: < 24 } f when an.Date == DateTime.Today => $"{(int)f.TotalHours} saat önce",
            _ => char.ToLower(KisaTarih(an)[0], Tr) + KisaTarih(an)[1..]
        };

        /// <summary>Geçmişe doğru sıralı listelerin başlıkları: "Bugün", "Dün", "Önceki 7 gün", "Kasım", "2025"</summary>
        public static string GecmisGrubu(DateTime tarih) => (DateTime.Today - tarih.Date).Days switch
        {
            <= 0 => "Bugün",
            1 => "Dün",
            <= 7 => "Önceki 7 gün",
            <= 30 => "Önceki 30 gün",
            _ => tarih.ToString(tarih.Year == DateTime.Today.Year ? "MMMM" : "yyyy", Tr)
        };

        /// <summary>Notun başını biçim işaretlerinden ayıklayıp tek satıra indirir.</summary>
        public static string NotOzeti(string? icerik)
        {
            var metin = Regex.Replace(icerik ?? "", @"\[([^\]\n]+)\]\([^)\n]*\)", "$1");
            metin = Regex.Replace(metin, @"^[ \t]*(```.*|[-*_]{3,}[ \t]*|[|:\- \t]*\|[|:\- \t]*)\r?$|^[ \t]*(#{1,6}|>|[-*+]|\d+\.)[ \t]+(\[[ xX]\])?|\*\*|__|~~|`", "", RegexOptions.Multiline);
            metin = Regex.Replace(metin.Trim(), @"(?<=[\w)])\s*\n\s*", ", ");
            return Regex.Replace(metin, @"\s+", " ");
        }
    }
}
