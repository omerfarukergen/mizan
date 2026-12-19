using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mizan.Models
{
    [Table("AliskanlikKayitlari")]
    public class AliskanlikKayit
    {
        [Key]
        public int Id { get; set; }

        public int AliskanlikId { get; set; }
        public Aliskanlik? Aliskanlik { get; set; }

        [DataType(DataType.Date)]
        public DateTime Tarih { get; set; } = DateTime.Today;

        public bool TamamlandiMi { get; set; } = false;
    }
}
