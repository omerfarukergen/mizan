using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mizan.Models
{
    /// <summary>
    /// Kullanıcının ortak (sistem) bir gider kategorisi için belirlediği kişisel aylık limit.
    /// Kayıt varsa kategorinin varsayılan limitinin yerine geçer; AylikLimit null ise "limitsiz" demektir.
    /// </summary>
    [Table("KullaniciButceLimitleri")]
    public class KullaniciButceLimiti
    {
        [Key]
        public int Id { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? AylikLimit { get; set; }

        public int KategoriId { get; set; }
        public Kategori? Kategori { get; set; }

        public int KullaniciId { get; set; }
        public Kullanici? Kullanici { get; set; }
    }
}
