using System.ComponentModel.DataAnnotations;

namespace Mizan.Models.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Kullanıcı adını yaz.")]
        public string KullaniciAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Parolanı yaz.")]
        [DataType(DataType.Password)]
        public string Parola { get; set; } = string.Empty;

        public bool BeniHatirla { get; set; } = true;

        public string? ReturnUrl { get; set; }
    }

    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Adını yaz.")]
        [StringLength(100)]
        public string AdSoyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kullanıcı adını yaz.")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Kullanıcı adı en az 3 karakter olmalı.")]
        public string KullaniciAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Parolanı yaz.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Parola en az 8 karakter olmalı.")]
        [DataType(DataType.Password)]
        public string Parola { get; set; } = string.Empty;

        [Required(ErrorMessage = "Parolayı bir daha yaz.")]
        [DataType(DataType.Password)]
        [Compare("Parola", ErrorMessage = "İki parola aynı değil.")]
        public string ParolaTekrar { get; set; } = string.Empty;
    }
}
