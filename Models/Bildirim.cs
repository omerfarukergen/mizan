using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mizan.Models
{
    [Table("Bildirimler")]
    public class Bildirim
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(150)]
        public string Baslik { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        public string Mesaj { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string Tur { get; set; } = "Sistem"; // "Hatirlatma", "Butce", "TekrarEden", "Sistem"

        public bool OkunduMu { get; set; } = false;

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        [StringLength(250)]
        public string? IlgiliUrl { get; set; }

        public int KullaniciId { get; set; }
        public Kullanici? Kullanici { get; set; }
    }
}
