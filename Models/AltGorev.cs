using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mizan.Models
{
    [Table("AltGorevler")]
    public class AltGorev
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Alt görev başlığı zorunludur.")]
        [StringLength(200)]
        public string Baslik { get; set; } = string.Empty;

        public bool TamamlandiMi { get; set; } = false;

        public int Sira { get; set; } = 0;

        public int GorevId { get; set; }
        public Gorev? Gorev { get; set; }
    }
}
