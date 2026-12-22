using Mizan.Models.ViewModels;

namespace Mizan.Services
{
    /// <summary>
    /// Doğal dil girdilerini analiz eden asistan servis arayüzü.
    /// GeminiAsistanService birincil sağlayıcıdır; hata veya boş API anahtarı durumunda YerelAsistanService'e düşer.
    /// </summary>
    public interface IAsistanService
    {
        Task<AsistanYanitDto> MesajAnalizEtAsync(string mesaj, int? kullaniciId = null, CancellationToken cancellationToken = default);
    }
}
