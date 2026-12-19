using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mizan.Models
{
    [Table("OdakOturumlari")]
    public class OdakOturumu
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(30)]
        public string Mod { get; set; } = "Pomodoro"; // "Pomodoro", "GeriSayim", "Kronometre"

        [Range(1, 600)]
        public int SureDakika { get; set; }

        public DateTime BaslangicZamani { get; set; } = DateTime.Now;
        public DateTime BitisZamani { get; set; } = DateTime.Now;

        public int? GorevId { get; set; }
        public Gorev? Gorev { get; set; }

        public int KullaniciId { get; set; }
        public Kullanici? Kullanici { get; set; }
    }
}
