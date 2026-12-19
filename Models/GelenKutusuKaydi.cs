using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mizan.Models
{
    [Table("GelenKutusu")]
    public class GelenKutusuKaydi
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "İçerik zorunludur.")]
        [StringLength(1000)]
        public string Icerik { get; set; } = string.Empty;

        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

        public bool IslendiMi { get; set; } = false;

        public int Durum { get; set; } = 1;

        public int KullaniciId { get; set; }
        public Kullanici? Kullanici { get; set; }
    }
}
