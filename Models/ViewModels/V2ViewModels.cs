using System.ComponentModel.DataAnnotations;

namespace Mizan.Models.ViewModels
{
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
        [Required(ErrorMessage = "Adını yaz.")]
        [StringLength(100)]
        public string AdSoyad { get; set; } = string.Empty;

        public string KullaniciAdi { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "E-posta adresi eksik görünüyor.")]
        [StringLength(150)]
        public string? Email { get; set; }

        [StringLength(120)]
        public string? Unvan { get; set; }

        [StringLength(30)]
        public string? Telefon { get; set; }

        [Required]
        public string ParaBirimi { get; set; } = "₺";

        public decimal? AylikTasarrufHedefi { get; set; }

        public bool EmailHatirlatmaAktif { get; set; } = true;

        public bool TarayiciBildirimAktif { get; set; } = true;

        public string? ProfilResmiYolu { get; set; }
        public string Rol { get; set; } = "User";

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
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Yeni parola en az 8 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        public string YeniParola { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yeni parola tekrarı zorunludur.")]
        [Compare("YeniParola", ErrorMessage = "Yeni parolalar eşleşmiyor.")]
        [DataType(DataType.Password)]
        public string YeniParolaTekrar { get; set; } = string.Empty;
    }
}
