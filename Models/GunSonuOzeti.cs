using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mizan.Models
{
    [Table("GunSonuOzetleri")]
    public class GunSonuOzeti
    {
        [Key]
        public int Id { get; set; }

        [DataType(DataType.Date)]
        public DateTime Tarih { get; set; } = DateTime.Today;

        [Required]
        [StringLength(30)]
        public string Mod { get; set; } = "Sakin"; // "Verimli", "Sakin", "Yorgun", "Daginik"

        [StringLength(1000)]
        public string? GunSonuNotu { get; set; }

        public int ErtelenenGorevSayisi { get; set; } = 0;

        public int KullaniciId { get; set; }
        public Kullanici? Kullanici { get; set; }
    }
}
