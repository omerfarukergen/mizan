using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mizan.Models
{
    [Table("Aliskanliklar")]
    public class Aliskanlik
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Alışkanlığın adını yaz.")]
        [StringLength(120)]
        public string Ad { get; set; } = string.Empty;

        /// <summary>Artık gösterilmez; eski kayıtların yedeğinde kalır.</summary>
        [StringLength(20)]
        public string? Ikon { get; set; }

        [Range(1, 365, ErrorMessage = "1 ile 365 arasında bir gün sayısı yaz.")]
        public int HedefGunSayisi { get; set; } = 21;

        public int Durum { get; set; } = 1;

        public int KullaniciId { get; set; }
        public Kullanici? Kullanici { get; set; }

        public ICollection<AliskanlikKayit> Kayitlar { get; set; } = new List<AliskanlikKayit>();
    }
}
