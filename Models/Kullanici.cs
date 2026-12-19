using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mizan.Models
{
    [Table("Kullanicilar")]
    public class Kullanici
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Kullanıcı adı zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Kullanıcı Adı")]
        public string KullaniciAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Parola zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Parola")]
        public string Parola { get; set; } = string.Empty;

        [StringLength(100)]
        [Display(Name = "Ad Soyad")]
        public string? AdSoyad { get; set; }

        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(150)]
        [Display(Name = "E-Posta")]
        public string? Email { get; set; }

        [Required]
        [StringLength(20)]
        [Display(Name = "Rol")]
        public string Rol { get; set; } = "User";

        [Display(Name = "Durum")]
        public int Durum { get; set; } = 1;

        public ICollection<NotKaydi> Notlar { get; set; } = new List<NotKaydi>();
        public ICollection<Gorev> Gorevler { get; set; } = new List<Gorev>();
        public ICollection<Harcama> Harcamalar { get; set; } = new List<Harcama>();
        public ICollection<AjandaMesaji> AjandaMesajlari { get; set; } = new List<AjandaMesaji>();
        public ICollection<Aliskanlik> Aliskanliklar { get; set; } = new List<Aliskanlik>();
        public ICollection<OdakOturumu> OdakOturumlari { get; set; } = new List<OdakOturumu>();
        public ICollection<TekrarEdenIslem> TekrarEdenIslemler { get; set; } = new List<TekrarEdenIslem>();
        public ICollection<FinansHedef> FinansHedefleri { get; set; } = new List<FinansHedef>();
        public ICollection<GelenKutusuKaydi> GelenKutusuKayitlari { get; set; } = new List<GelenKutusuKaydi>();
        public ICollection<GunSonuOzeti> GunSonuOzetleri { get; set; } = new List<GunSonuOzeti>();
        public ICollection<OnemliGun> OnemliGunler { get; set; } = new List<OnemliGun>();
        public ICollection<Bildirim> Bildirimler { get; set; } = new List<Bildirim>();
        public ICollection<YerImi> YerImleri { get; set; } = new List<YerImi>();
    }
}
