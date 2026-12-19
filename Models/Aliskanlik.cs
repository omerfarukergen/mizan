using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mizan.Models
{
    [Table("Aliskanliklar")]
    public class Aliskanlik
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Alışkanlık adı zorunludur.")]
        [StringLength(120)]
        [Display(Name = "Alışkanlık Adı")]
        public string Ad { get; set; } = string.Empty;

        [StringLength(20)]
        [Display(Name = "İkon")]
        public string? Ikon { get; set; }

        [Range(1, 365, ErrorMessage = "Hedef gün sayısı 1 ile 365 arasında olmalıdır.")]
        [Display(Name = "Hedef Gün Sayısı")]
        public int HedefGunSayisi { get; set; } = 21;

        [Display(Name = "Durum")]
        public int Durum { get; set; } = 1;

        public int KullaniciId { get; set; }
        public Kullanici? Kullanici { get; set; }

        public ICollection<AliskanlikKayit> Kayitlar { get; set; } = new List<AliskanlikKayit>();
    }
}
