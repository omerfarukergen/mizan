using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mizan.Models
{
    [Table("RadarOgeleri")]
    public class RadarOgesi
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(300)]
        public string Baslik { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Ozet { get; set; }

        [StringLength(200)]
        public string? NedenOnemli { get; set; }

        [Required]
        [StringLength(1500)]
        public string Link { get; set; } = string.Empty;

        [Required]
        [MaxLength(64)]
        public string LinkHash { get; set; } = string.Empty;

        [StringLength(120)]
        public string? Kaynak { get; set; }

        [Required]
        [StringLength(30)]
        public string Kategori { get; set; } = "Dunya"; // "Dunya" | "Finans" | "Egitim" | "Sertifika" | "Ozel"

        public int? IlgiAlaniId { get; set; }
        public IlgiAlani? IlgiAlani { get; set; }

        public int OnemPuani { get; set; } = 5; // 1 - 10

        public DateTime YayinTarihi { get; set; } = DateTime.Now;

        public DateTime EklenmeTarihi { get; set; } = DateTime.Now;

        public DateTime? SonTarihTahmini { get; set; }

        [Required]
        [StringLength(20)]
        public string AnalizKaynagi { get; set; } = "Yerel"; // "AI" | "Yerel"

        public bool OkunduMu { get; set; } = false;

        public bool KaydedildiMi { get; set; } = false;

        public bool MailGonderildiMi { get; set; } = false;

        public int KullaniciId { get; set; }
        public Kullanici? Kullanici { get; set; }
    }
}
