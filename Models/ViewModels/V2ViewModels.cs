using System.ComponentModel.DataAnnotations;

namespace Mizan.Models.ViewModels
{
    public class AliskanlikKartViewModel
    {
        public Aliskanlik Aliskanlik { get; set; } = null!;
        public int GuncelSeri { get; set; }
        public bool BugunTamamlandi { get; set; }
        public List<AliskanlikGunDurum> Son14Gun { get; set; } = new();
    }

    public class AliskanlikGunDurum
    {
        public DateTime Tarih { get; set; }
        public bool TamamlandiMi { get; set; }
    }

    public class TakvimAyViewModel
    {
        public int Yil { get; set; }
        public int Ay { get; set; }
        public DateTime AyBasi { get; set; }
        public DateTime OncekiAy { get; set; }
        public DateTime SonrakiAy { get; set; }
        public List<TakvimGunHucre> Gunler { get; set; } = new();
        public List<Kategori> GorevKategorileri { get; set; } = new();
    }

    public class TakvimGunHucre
    {
        public DateTime Tarih { get; set; }
        public bool BuAydaMi { get; set; }
        public bool BugunMu { get; set; }
        public int GorevSayisi { get; set; }
        public int HarcamaSayisi { get; set; }
        public int NotSayisi { get; set; }
        public int OdakDakika { get; set; }
        public int TekrarEdenSayisi { get; set; }
        public List<string> OnemliGunBasliklari { get; set; } = new();
    }

    public class HaftalikOzetViewModel
    {
        public DateTime BaslangicTarihi { get; set; }
        public DateTime BitisTarihi { get; set; }

        public int ToplamGorevSayisi { get; set; }
        public int TamamlananGorevSayisi { get; set; }
        public int GorevTamamlamaOrani => ToplamGorevSayisi > 0
            ? (int)Math.Round((double)TamamlananGorevSayisi * 100 / ToplamGorevSayisi)
            : 0;

        public int ToplamOdakDakika { get; set; }
        public int OdakOturumSayisi { get; set; }
        public List<GorevOdakOzet> EnCokOdaklanilanGorevler { get; set; } = new();

        public int AliskanlikUyumYuzdesi { get; set; }
        public int ToplamAliskanlikTamamlama { get; set; }
        public int HedefAliskanlikTamamlama { get; set; }

        public decimal HaftalikToplamHarcama { get; set; }
        public List<KategoriHarcamaOzet> HarcamaKategoriDagilimi { get; set; } = new();
        public List<string> MizanIcgoruleri { get; set; } = new();
    }

    public class GorevOdakOzet
    {
        public string GorevBaslik { get; set; } = string.Empty;
        public int ToplamDakika { get; set; }
        public int OturumSayisi { get; set; }
    }

    public class KategoriHarcamaOzet
    {
        public string KategoriAdi { get; set; } = string.Empty;
        public decimal Tutar { get; set; }
        public int Yuzde { get; set; }
    }

    public class ProfilViewModel
    {
        [Required(ErrorMessage = "Ad soyad zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        [Display(Name = "Kullanıcı Adı")]
        public string KullaniciAdi { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(150)]
        [Display(Name = "E-Posta Adresi")]
        public string? Email { get; set; }

        [StringLength(120)]
        [Display(Name = "Ünvan / Kısa Biyografi")]
        public string? Unvan { get; set; }

        [StringLength(30)]
        [Display(Name = "Telefon (Opsiyonel)")]
        public string? Telefon { get; set; }

        [Required]
        [Display(Name = "Varsayılan Para Birimi")]
        public string ParaBirimi { get; set; } = "₺";

        [Display(Name = "Aylık Tasarruf Hedefi")]
        public decimal? AylikTasarrufHedefi { get; set; }

        [Display(Name = "E-Posta Hatırlatıcıları")]
        public bool EmailHatirlatmaAktif { get; set; } = true;

        [Display(Name = "Tarayıcı Bildirimleri")]
        public bool TarayiciBildirimAktif { get; set; } = true;

        public string? ProfilResmiYolu { get; set; }
        public string Rol { get; set; } = "User";

        // Hesap İstatistikleri
        public DateTime KayitTarihi { get; set; }
        public int ToplamTamamlananGorev { get; set; }
        public int ToplamNotSayisi { get; set; }
        public int EnUzunAliskanlikSerisi { get; set; }
    }

    public class SifreDegistirViewModel
    {
        [Required(ErrorMessage = "Mevcut parola zorunludur.")]
        [DataType(DataType.Password)]
        public string MevcutParola { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yeni parola zorunludur.")]
        [StringLength(100, MinimumLength = 4, ErrorMessage = "Yeni parola en az 4 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        public string YeniParola { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yeni parola tekrarı zorunludur.")]
        [Compare("YeniParola", ErrorMessage = "Yeni parolalar eşleşmiyor.")]
        [DataType(DataType.Password)]
        public string YeniParolaTekrar { get; set; } = string.Empty;
    }
}
