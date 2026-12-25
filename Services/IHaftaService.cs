using Mizan.Models.ViewModels;

namespace Mizan.Services
{
    public interface IHaftaService
    {
        Task<HaftaViewModel> HaftaGetirAsync(int kullaniciId, DateTime? acikGun = null, CancellationToken cancellationToken = default);
        Task<AyViewModel> AyGetirAsync(int kullaniciId, DateTime gun, CancellationToken cancellationToken = default);
        Task<MenuSayilari> MenuSayilariAsync(int kullaniciId, CancellationToken cancellationToken = default);
    }
}
