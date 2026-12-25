using Mizan.Models;

namespace Mizan.Services
{
    /// <summary>Para satırlarının simgesi ve rengi. Kullanıcının kendi kategorisi kendi rengini korur.</summary>
    public static class ParaSimgesi
    {
        public static (string Ad, string Renk) Bul(bool gelirMi, Kategori? kategori, string? baslik = null, string? ikon = null, bool sabit = false)
        {
            var (ad, renk) = gelirMi ? ("gelir", "yesil") : IkonEslestirmeHelper.EslestirVeyaVarsayilan(ikon, baslik, kategori?.Ikon) switch
            {
                "🏠" => ("ev", "mor"),
                "☕" or "🍔" => ("fincan", "kirmizi"),
                "🛒" => ("sepet", "turkuaz"),
                "⚡" or "📶" => ("simsek", "turuncu"),
                "🚌" or "🚕" or "⛽" or "✈️" => ("yol", "mavi"),
                "🎵" or "🎬" or "🎮" => ("oynat", "lacivert"),
                "📚" or "🎓" => ("kitap", "turuncu"),
                "💊" or "🏋️" or "✂️" => ("kalp", "kirmizi"),
                "💻" => ("ekran", "gri"),
                _ when sabit => ("yinele", "lacivert"),
                _ => ("etiket", "gri")
            };

            return (ad, kategori is { KullaniciId: not null, Renk.Length: > 0 } ? kategori.Renk : $"var(--{renk})");
        }

        public static (string Ad, string Renk) Bul(Harcama h) => Bul(h.IslemTuru == "Gelir", h.Kategori, h.Baslik, h.Ikon, h.TekrarEdenIslemId != null);

        public static (string Ad, string Renk) Bul(TekrarEdenIslem t) => Bul(t.IslemTuru == "Gelir", t.Kategori, t.Baslik, sabit: true);
    }
}
