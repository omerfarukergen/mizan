using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mizan.Models
{
    [Table("TekrarEdenIslemler")]
    public class TekrarEdenIslem
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Başlık zorunludur.")]
        [StringLength(150)]
        [Display(Name = "Başlık")]
        public string Baslik { get; set; } = string.Empty;

        [Required]
        [Range(0.01, 999999999.99, ErrorMessage = "Tutar 0'dan büyük olmalıdır.")]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Tutar (₺)")]
        public decimal Tutar { get; set; }

        [Required]
        [StringLength(20)]
        [Display(Name = "İşlem Türü")]
        public string IslemTuru { get; set; } = "Gider"; // "Gelir" / "Gider"

        [Required]
        [StringLength(20)]
        [Display(Name = "Periyot")]
        public string Periyot { get; set; } = "Aylik"; // "Aylik" / "Haftalik" / "Yillik"

        [Range(1, 31, ErrorMessage = "İşlem günü 1 ile 31 arasında olmalıdır.")]
        [Display(Name = "İşlem Günü")]
        public int IslemGunu { get; set; } = 1;

        [Display(Name = "Son İşlenme Tarihi")]
        public DateTime? SonIslenmeTarihi { get; set; }

        [Display(Name = "Aktif Mi")]
        public bool AktifMi { get; set; } = true;

        public int Durum { get; set; } = 1;

        [Display(Name = "Kategori")]
        public int? KategoriId { get; set; }
        public Kategori? Kategori { get; set; }

        public int KullaniciId { get; set; }
        public Kullanici? Kullanici { get; set; }
    }
}
