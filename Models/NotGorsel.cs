using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mizan.Models
{
    [Table("NotGorselleri")]
    public class NotGorsel
    {
        [Key]
        public int Id { get; set; }

        public int NotKaydiId { get; set; }
        public NotKaydi? NotKaydi { get; set; }

        [Required]
        [StringLength(500)]
        public string DosyaYolu { get; set; } = string.Empty;

        public DateTime YuklenmeTarihi { get; set; } = DateTime.Now;
    }
}
