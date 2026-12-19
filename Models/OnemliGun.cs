using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mizan.Models
{
    [Table("OnemliGunler")]
    public class OnemliGun
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Başlık zorunludur.")]
        [StringLength(150)]
        [Display(Name = "Başlık")]
        public string Baslik { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Hedef Tarih")]
        public DateTime HedefTarih { get; set; } = DateTime.Today.AddDays(7);

        [StringLength(300)]
        [Display(Name = "Açıklama")]
        public string? Aciklama { get; set; }

        public bool SabitlendiMi { get; set; } = true;

        public int Durum { get; set; } = 1;

        public int KullaniciId { get; set; }
        public Kullanici? Kullanici { get; set; }
    }
}
