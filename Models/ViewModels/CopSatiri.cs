namespace Mizan.Models.ViewModels
{
    /// <summary>Çöp kutusundaki bir satır. Tur: "not", "gorev" ya da "finans".</summary>
    public record CopSatiri(string Tur, int Id, string Baslik, string? Kategori, DateTime? Tarih, decimal? Tutar = null);
}
