using System.Text.RegularExpressions;

namespace Mizan.Services
{
    /// <summary>Haberin özeti ve kaynağı, okunacak haliyle.</summary>
    public static class RadarMetni
    {
        private static readonly char[] Ayraclar = [' ', '-', '–', '—', '|', ':', '.', '…'];

        /// <summary>Google Haberler özet yerine "başlık + kaynak adı" gönderir. Başlığa bir şey katmayan özet boş sayılır.</summary>
        public static string? Ozet(string baslik, string? ozet, string? kaynak)
        {
            var o = Duz(ozet);
            var b = Duz(baslik);
            if (o.Length == 0) return null;
            // Başlık özetten uzunsa özet kesilmiş olabilir
            if (b.StartsWith(o, StringComparison.OrdinalIgnoreCase)) return null;
            if (b.Length == 0 || !o.StartsWith(b, StringComparison.OrdinalIgnoreCase)) return ozet;

            var kalan = o[b.Length..].Trim(Ayraclar);
            return kalan.Length == 0
                || Duz(kaynak).StartsWith(kalan, StringComparison.OrdinalIgnoreCase)
                || string.Equals(Kaynak(kalan), Kaynak(kaynak), StringComparison.OrdinalIgnoreCase) ? null : ozet;
        }

        /// <summary>"https://www.ornek.com/" yerine "ornek.com"; adı olan kaynak aynen kalır.</summary>
        public static string? Kaynak(string? kaynak)
        {
            var ad = kaynak?.Trim();
            if (string.IsNullOrEmpty(ad)) return null;
            return Regex.Match(ad, @"^(?:https?://(?:www\.)?|www\.)([^/\s?#]+)\S*$", RegexOptions.IgnoreCase) is { Success: true } m ? m.Groups[1].Value : ad;
        }

        private static string Duz(string? metin) => Regex.Replace(metin ?? "", @"\s+", " ").Trim(Ayraclar);
    }
}
