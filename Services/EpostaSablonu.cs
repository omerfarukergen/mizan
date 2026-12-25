using System.Globalization;
using System.Net;
using System.Text;
using Mizan.Models;

namespace Mizan.Services
{
    /// <summary>Bütün e-postaların ortak görünümü. E-posta uygulamaları stil dosyası okumadığı için stiller satır içinde.</summary>
    public static class EpostaSablonu
    {
        private const string Soluk = "color:#63636b;";
        private static readonly CultureInfo Tr = new("tr-TR");

        /// <param name="icerik">Hazır HTML; ötekiler düz metindir.</param>
        public static string Sayfa(string baslik, string altBaslik, string icerik, string altNot) => $@"<!DOCTYPE html>
<html lang=""tr"">
<head><meta charset=""utf-8""><meta name=""viewport"" content=""width=device-width""><meta name=""color-scheme"" content=""light""></head>
<body style=""margin:0;padding:28px 14px;background:#f2f2f7;color:#111;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',sans-serif;font-size:15px;line-height:1.45;"">
<div style=""max-width:560px;margin:0 auto;"">
<h1 style=""margin:0 6px 4px;font-size:26px;line-height:1.2;"">{Kacis(baslik)}</h1>
<p style=""margin:0 6px 20px;{Soluk}"">{Kacis(altBaslik)}</p>
{icerik}<p style=""margin:22px 6px 0;font-size:13px;{Soluk}"">{Kacis(altNot)}</p>
</div>
</body>
</html>";

        public static string Hatirlatma(string? ad, Gorev gorev)
        {
            var satirlar = new List<string>();
            if (!string.IsNullOrWhiteSpace(gorev.Aciklama)) satirlar.Add(Kacis(gorev.Aciklama).ReplaceLineEndings("<br>"));
            if (gorev.SonTarih is { } son) satirlar.Add($"Son tarih <b>{son.ToString("d MMMM dddd", Tr)}</b>");
            if (gorev.Oncelik == "Yuksek") satirlar.Add("Önemli olarak işaretledin.");

            return Sayfa(gorev.Baslik, $"Merhaba {ad}, bu işi hatırlatmamı istemiştin.", Kutu(satirlar),
                "Hatırlatma e-postalarını Mizan'da Hesap sayfasından kapatabilirsin.");
        }

        /// <summary>Haberleri konularına ayırır; bir haber yalnız bir bölümde görünür.</summary>
        public static string Haberler(string baslik, string altBaslik, IEnumerable<RadarOgesi> haberler, string altNot)
        {
            var sb = new StringBuilder();
            foreach (var bolum in haberler.GroupBy(h => BolumAdi(h.Kategori)))
            {
                sb.Append($"<h2 style=\"margin:22px 6px 8px;font-size:18px;\">{bolum.Key}</h2>\n");
                sb.Append(Kutu(bolum.Select(Haber)));
            }
            return Sayfa(baslik, altBaslik, sb.ToString(), altNot);
        }

        private static string BolumAdi(string? kategori) => kategori switch
        {
            "Dunya" => "Dünya",
            "Finans" => "Finans",
            "Sertifika" or "Egitim" => "Sertifika ve eğitim",
            _ => "İlgi dalların"
        };

        private static string Haber(RadarOgesi h)
        {
            var sb = new StringBuilder($"<a href=\"{Kacis(h.Link)}\" style=\"color:#111;font-weight:600;text-decoration:none;\">{Kacis(h.Baslik)}</a>");
            if (RadarMetni.Ozet(h.Baslik, h.Ozet, h.Kaynak) is { } ozet) sb.Append($"<br>{Kacis(ozet)}");
            if (!string.IsNullOrWhiteSpace(h.NedenOnemli)) sb.Append($"<br>{Kacis(h.NedenOnemli)}");

            var kunye = string.Join(", ", new[] { RadarMetni.Kaynak(h.Kaynak), h.YayinTarihi.ToString("d MMMM", Tr) }.Where(p => p != null));
            sb.Append($"<br><span style=\"font-size:13px;{Soluk}\">{Kacis(kunye)}</span>");
            if (h.SonTarihTahmini is { } son && son.Date >= DateTime.Today)
                sb.Append($"<br><b style=\"font-size:13px;color:#c9281f;\">Son başvuru {son.ToString("d MMMM", Tr)}</b>");
            return sb.ToString();
        }

        private static string Kutu(IEnumerable<string> satirlar)
        {
            var sb = new StringBuilder();
            foreach (var satir in satirlar)
                sb.Append($"<div style=\"padding:13px 16px;{(sb.Length > 0 ? "border-top:1px solid #e2e2e8;" : "")}\">{satir}</div>\n");
            return sb.Length == 0 ? "" : $"<div style=\"background:#fff;border-radius:14px;\">\n{sb}</div>\n";
        }

        private static string Kacis(string? metin) => WebUtility.HtmlEncode(metin ?? "");
    }
}
