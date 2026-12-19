using Mizan.Models.ViewModels;

namespace Mizan.Services
{
    /// <summary>
    /// Doğal dil girdilerini analiz eden asistan servis arayüzü.
    /// Program.cs içinde tek satır değiştirilerek YerelAsistanService yerine
    /// harici bir AI API servisi (ör. GeminiAsistanService) bağlanabilir.
    /// </summary>
    public interface IAsistanService
    {
        Task<AsistanYanitDto> MesajAnalizEtAsync(string mesaj);
    }
}
