using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mizan.Models
{
    [Table("IlgiAlanlari")]
    public class IlgiAlani
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "İlgi alanı adı zorunludur.")]
        [StringLength(100)]
        public string Ad { get; set; } = string.Empty;

        [StringLength(400)]
        public string? AnahtarKelimeler { get; set; }

        [StringLength(20)]
        public string? Ikon { get; set; } = "📡";

        [Required]
        [StringLength(10)]
        public string DilTercihi { get; set; } = "TR+EN"; // "TR" | "TR+EN"

        public int Durum { get; set; } = 1; // 1: Aktif, 0: Pasif

        public int KullaniciId { get; set; }
        public Kullanici? Kullanici { get; set; }

        public ICollection<RadarOgesi> RadarOgeleri { get; set; } = new List<RadarOgesi>();
    }
}
