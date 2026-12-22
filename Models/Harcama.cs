using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mizan.Models
{
    [Table("Harcamalar")]
    public class Harcama
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Harcama başlığı zorunludur.")]
        [StringLength(200)]
        [Display(Name = "Başlık")]
        public string Baslik { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tutar zorunludur.")]
        [Range(0.01, 999999999.99, ErrorMessage = "Tutar 0'dan büyük olmalıdır.")]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Tutar (₺)")]
        public decimal Tutar { get; set; }

        [Required(ErrorMessage = "Tarih zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Tarih")]
        public DateTime Tarih { get; set; } = DateTime.Today;

        [Required]
        [StringLength(20)]
        [Display(Name = "İşlem Türü")]
        public string IslemTuru { get; set; } = "Gider"; // "Gelir" veya "Gider"

        [StringLength(20)]
        [Display(Name = "Sembol / İkon")]
        public string? Ikon { get; set; }

        [StringLength(250)]
        [Display(Name = "Hesaplama Notu")]
        public string? HesaplamaNotu { get; set; }

        [StringLength(500)]
        [Display(Name = "Fiş / Fatura Görseli")]
        public string? FisResmiYolu { get; set; }

        [Display(Name = "Durum")]
        public int Durum { get; set; } = 1;

        [Display(Name = "Kategori")]
        public int? KategoriId { get; set; }
        public Kategori? Kategori { get; set; }

        public int? TekrarEdenIslemId { get; set; }
        public TekrarEdenIslem? TekrarEdenIslem { get; set; }

        public int KullaniciId { get; set; }
        public Kullanici? Kullanici { get; set; }
    }
}
