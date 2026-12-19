using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mizan.Models
{
    [Table("YerImleri")]
    public class YerImi
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Başlık zorunludur.")]
        [StringLength(80)]
        public string Baslik { get; set; } = string.Empty;

        [Required(ErrorMessage = "URL zorunludur.")]
        [StringLength(500)]
        public string Url { get; set; } = string.Empty;

        [StringLength(20)]
        public string? Ikon { get; set; } = "🔗";

        public int Sira { get; set; } = 0;

        public int Durum { get; set; } = 1;

        public int KullaniciId { get; set; }
        public Kullanici? Kullanici { get; set; }
    }
}
