using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mizan.Models
{
    [Table("Notlar")]
    public class NotKaydi
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Not başlığı zorunludur.")]
        [StringLength(200)]
        [Display(Name = "Başlık")]
        public string Baslik { get; set; } = string.Empty;

        [Display(Name = "İçerik")]
        public string? Icerik { get; set; }

        [Display(Name = "Oluşturma Tarihi")]
        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        [Display(Name = "Güncelleme Tarihi")]
        public DateTime GuncellemeTarihi { get; set; } = DateTime.Now;

        [Display(Name = "Sabitlendi Mi")]
        public bool SabitlendiMi { get; set; } = false;

        [StringLength(500)]
        [Display(Name = "Kapak Görseli")]
        public string? KapakResmiYolu { get; set; }

        [Display(Name = "Durum")]
        public int Durum { get; set; } = 1;

        [Display(Name = "Kategori")]
        public int? KategoriId { get; set; }
        public Kategori? Kategori { get; set; }

        public int KullaniciId { get; set; }
        public Kullanici? Kullanici { get; set; }

        public ICollection<NotGorsel> Gorseller { get; set; } = new List<NotGorsel>();
    }
}
