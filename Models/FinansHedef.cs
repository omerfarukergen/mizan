using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mizan.Models
{
    [Table("FinansHedefleri")]
    public class FinansHedef
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Hedef başlığı zorunludur.")]
        [StringLength(150)]
        [Display(Name = "Hedef Başlığı")]
        public string Baslik { get; set; } = string.Empty;

        [Required]
        [Range(1, 999999999.99, ErrorMessage = "Hedef tutar 0'dan büyük olmalıdır.")]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Hedef Tutar (₺)")]
        public decimal HedefTutar { get; set; }

        [Range(0, 999999999.99)]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Biriken Tutar (₺)")]
        public decimal BirikenTutar { get; set; } = 0m;

        [DataType(DataType.Date)]
        [Display(Name = "Hedef Tarih")]
        public DateTime? HedefTarih { get; set; }

        public int Durum { get; set; } = 1;

        public int KullaniciId { get; set; }
        public Kullanici? Kullanici { get; set; }
    }
}
