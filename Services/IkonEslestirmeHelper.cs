using System.Globalization;

namespace Mizan.Services
{
    public static class IkonEslestirmeHelper
    {
        private static readonly CultureInfo TrCulture = new("tr-TR");

        private static readonly (string[] AnahtarKelimeler, string Ikon)[] Kurallar =
        {
            (new[] { "kira", "aidat", "yurt", "ev", "daire" }, "🏠"),
            (new[] { "kahve", "starbucks", "espresso", "latte", "çay", "cay" }, "☕"),
            (new[] { "market", "migros", "bim", "a101", "şok", "sok", "manav" }, "🛒"),
            (new[] { "yemek", "döner", "doner", "burger", "pizza", "restoran", "lokanta", "kantin" }, "🍔"),
            (new[] { "elektrik", "doğalgaz", "dogalgaz", "su", "fatura" }, "⚡"),
            (new[] { "internet", "wifi", "telefon faturası", "telefon faturasi", "turkcell", "vodafone", "türk telekom", "turk telekom" }, "📶"),
            (new[] { "otobüs", "otobus", "metro", "metrobüs", "metrobus", "tren", "ulaşım", "ulasim", "tramvay", "kart dolum" }, "🚌"),
            (new[] { "taksi", "uber", "martı", "marti" }, "🚕"),
            (new[] { "benzin", "akaryakıt", "akaryakit", "motorin", "lpg", "otopark" }, "⛽"),
            (new[] { "spotify", "müzik", "muzik" }, "🎵"),
            (new[] { "netflix", "sinema", "film", "dizi", "youtube", "disney", "blutv" }, "🎬"),
            (new[] { "burs", "kyk", "harçlık", "harclik" }, "🎓"),
            (new[] { "maaş", "maas", "avans", "prim" }, "💰"),
            (new[] { "freelance", "proje", "tasarım", "tasarim", "yazılım", "yazilim" }, "💼"),
            (new[] { "kitap", "defter", "kırtasiye", "kirtasiye", "kurs", "okul", "sınav", "sinav" }, "📚"),
            (new[] { "eczane", "ilaç", "ilac", "doktor", "hastane", "sağlık", "saglik" }, "💊"),
            (new[] { "bilgisayar", "telefon", "kulaklık", "kulaklik", "teknoloji", "elektronik", "şarj", "sarj" }, "💻"),
            (new[] { "oyun", "steam", "playstation", "xbox" }, "🎮"),
            (new[] { "kıyafet", "kiyafet", "giyim", "ayakkabı", "ayakkabi", "pantolon", "mont" }, "👕"),
            (new[] { "uçak", "ucak", "otel", "tatil", "bilet", "seyahat" }, "✈️"),
            (new[] { "hediye", "bağış", "bagis" }, "🎁"),
            (new[] { "spor", "salon", "gym" }, "🏋️"),
            (new[] { "berber", "kuaför", "kuafor", "bakım", "bakim" }, "✂️")
        };

        public static string? TahminEt(string? metin)
        {
            if (string.IsNullOrWhiteSpace(metin)) return null;
            var kucuk = metin.ToLower(TrCulture);
            var kelimeler = kucuk.Split([' ', ',', '.', '-', '/', '(', ')', '\'', '’'], StringSplitOptions.RemoveEmptyEntries);

            // "ev" ya da "su" gibi kısa kelimeler başka kelimelerin içinde geçince sayılmaz
            foreach (var (anahtarlar, ikon) in Kurallar)
            {
                if (anahtarlar.Any(a => a.Contains(' ') ? kucuk.Contains(a) : kelimeler.Any(k => a.Length > 3 ? k.StartsWith(a, StringComparison.Ordinal) : k == a)))
                    return ikon;
            }

            return null;
        }

        public static string EslestirVeyaVarsayilan(string? mevcutIkon, string? baslik, string? kategoriIkonu = null)
        {
            if (!string.IsNullOrWhiteSpace(mevcutIkon))
                return mevcutIkon.Trim();

            var tahmin = TahminEt(baslik);
            if (!string.IsNullOrWhiteSpace(tahmin))
                return tahmin;

            if (!string.IsNullOrWhiteSpace(kategoriIkonu))
                return kategoriIkonu.Trim();

            return "🏷️";
        }
    }
}
