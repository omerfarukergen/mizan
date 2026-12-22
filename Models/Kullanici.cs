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
        [StringLength(256)]
        [Display(Name = "Parola")]
        public string Parola { get; set; } = string.Empty;

        [StringLength(100)]
        [Display(Name = "Ad Soyad")]
        public string? AdSoyad { get; set; }

        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(150)]
        [Display(Name = "E-Posta")]
        public string? Email { get; set; }

        [StringLength(500)]
        [Display(Name = "Profil Fotoğrafı")]
        public string? ProfilResmiYolu { get; set; }

        [StringLength(120)]
        [Display(Name = "Ünvan / Biyografi")]
        public string? Unvan { get; set; }

        [StringLength(30)]
        [Display(Name = "Telefon")]
        public string? Telefon { get; set; }

        [Required]
        [StringLength(10)]
        [Display(Name = "Para Birimi")]
        public string ParaBirimi { get; set; } = "₺";

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Aylık Tasarruf Hedefi")]
        public decimal? AylikTasarrufHedefi { get; set; }

        [Display(Name = "Kayıt Tarihi")]
        public DateTime KayitTarihi { get; set; } = DateTime.Now;

        [Display(Name = "E-Posta Hatırlatıcıları")]
        public bool EmailHatirlatmaAktif { get; set; } = true;

        [Display(Name = "Tarayıcı Bildirimleri")]
        public bool TarayiciBildirimAktif { get; set; } = true;

        // V6: Mizan Radar tercihleri
        [Display(Name = "Günlük Radar Bülteni")]
        public bool RadarMailAktif { get; set; } = true;

        [Required]
        [StringLength(10)]
        [Display(Name = "Radar Bülten Saati")]
        public string RadarBultenSaati { get; set; } = "08:30";

        [Range(1, 10)]
        [Display(Name = "Kritik Önem Eşiği")]
        public int RadarKritikEsik { get; set; } = 8;

        [Display(Name = "Kritik Fırsat E-Postası")]
        public bool RadarKritikMailAktif { get; set; } = true;

        [Display(Name = "Global (İngilizce) Kaynaklar")]
        public bool RadarGlobalKaynakAktif { get; set; } = true;

        public DateTime? SonRadarTaramaTarihi { get; set; }

        public DateTime? SonRadarBultenTarihi { get; set; }

        // V7: Radar Sabah / Öğle / Akşam bülten slotları ve kritik mail cooldown
        [Display(Name = "Sabah Bülteni")]
        public bool RadarSabahAktif { get; set; } = true;

        [Required]
        [StringLength(10)]
        [Display(Name = "Sabah Bülten Saati")]
        public string RadarSabahSaat { get; set; } = "08:30";

        [Display(Name = "Öğle Bülteni")]
        public bool RadarOgleAktif { get; set; } = true;

        [Required]
        [StringLength(10)]
        [Display(Name = "Öğle Bülten Saati")]
        public string RadarOgleSaat { get; set; } = "13:00";

        [Display(Name = "Akşam Bülteni")]
        public bool RadarAksamAktif { get; set; } = true;

        [Required]
        [StringLength(10)]
        [Display(Name = "Akşam Bülten Saati")]
        public string RadarAksamSaat { get; set; } = "19:30";

        [StringLength(40)]
        public string? SonRadarSlotAnahtari { get; set; }

        public DateTime? SonKritikMailTarihi { get; set; }

        [Range(5, 1440)]
        [Display(Name = "Kritik Mail Bekleme (dk)")]
        public int KritikMailBeklemeDakika { get; set; } = 60;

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
        public ICollection<Kategori> OzelKategoriler { get; set; } = new List<Kategori>();
        public ICollection<IlgiAlani> IlgiAlanlari { get; set; } = new List<IlgiAlani>();
        public ICollection<RadarOgesi> RadarOgeleri { get; set; } = new List<RadarOgesi>();
    }
}
