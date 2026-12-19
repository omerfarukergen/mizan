using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mizan.Models
{
    [Table("AjandaMesajlari")]
    public class AjandaMesaji
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(2000)]
        public string Icerik { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string Gonderen { get; set; } = "Kullanici"; // "Kullanici" veya "Asistan"

        public DateTime Tarih { get; set; } = DateTime.Now;

        public int KullaniciId { get; set; }
        public Kullanici? Kullanici { get; set; }
    }
}
