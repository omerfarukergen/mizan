using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mizan.Models
{
    [Table("Gorevler")]
    public class Gorev
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Görev başlığı zorunludur.")]
        [StringLength(200)]
        [Display(Name = "Görev Başlığı")]
        public string Baslik { get; set; } = string.Empty;

        [StringLength(1000)]
        [Display(Name = "Açıklama")]
        public string? Aciklama { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Son Tarih")]
        public DateTime? SonTarih { get; set; }

        [Display(Name = "Hatırlatma Zamanı")]
        public DateTime? HatirlatmaZamani { get; set; }

        [Display(Name = "Mail Gönderildi Mi")]
        public bool MailGonderildiMi { get; set; } = false;

        [Required]
        [StringLength(20)]
        [Display(Name = "Öncelik")]
        public string Oncelik { get; set; } = "Orta"; // "Dusuk", "Orta", "Yuksek"

        [Display(Name = "Tamamlandı")]
        public bool TamamlandiMi { get; set; } = false;

        [Display(Name = "Durum")]
        public int Durum { get; set; } = 1;

        [Display(Name = "Kategori")]
        public int? KategoriId { get; set; }
        public Kategori? Kategori { get; set; }

        [Display(Name = "İlgili Not")]
        public int? NotKaydiId { get; set; }
        public NotKaydi? NotKaydi { get; set; }

        public int KullaniciId { get; set; }
        public Kullanici? Kullanici { get; set; }

        public ICollection<AltGorev> AltGorevler { get; set; } = new List<AltGorev>();
    }
}
