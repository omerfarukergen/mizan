using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mizan.Models
{
    [Table("Kategoriler")]
    public class Kategori
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Kategori adı zorunludur.")]
        [StringLength(80)]
        [Display(Name = "Kategori Adı")]
        public string KategoriAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kategori türü zorunludur.")]
        [StringLength(20)]
        [Display(Name = "Tür")]
        public string Tur { get; set; } = "Not"; // "Not", "Gorev", "Harcama", "Gelir"

        [StringLength(20)]
        [Display(Name = "İkon")]
        public string? Ikon { get; set; } = "🏷️";

        [StringLength(20)]
        [Display(Name = "Renk")]
        public string? Renk { get; set; } = "#71717a";

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Aylık Bütçe Limiti (₺)")]
        public decimal? AylikButceLimiti { get; set; }

        [Display(Name = "Durum")]
        public int Durum { get; set; } = 1;

        // NULL ise Admin'in herkese açık genel kategorisidir; doluysa kullanıcının kendi özel kategorisidir
        public int? KullaniciId { get; set; }
        public Kullanici? Kullanici { get; set; }

        public ICollection<NotKaydi> Notlar { get; set; } = new List<NotKaydi>();
        public ICollection<Gorev> Gorevler { get; set; } = new List<Gorev>();
        public ICollection<Harcama> Harcamalar { get; set; } = new List<Harcama>();
        public ICollection<TekrarEdenIslem> TekrarEdenIslemler { get; set; } = new List<TekrarEdenIslem>();
    }
}
