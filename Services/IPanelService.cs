using Mizan.Controllers;
using Mizan.Models.ViewModels;

namespace Mizan.Services
{
    public interface IPanelService
    {
        Task<object> HizliAraAsync(int kullaniciId, string? q, CancellationToken cancellationToken = default);

        Task<object> AsistanaSorAsync(int kullaniciId, string mesaj, CancellationToken cancellationToken = default);

        Task<object> AsistanIslemKaydetAsync(
            int kullaniciId,
            AsistanIslemDto request,
            CancellationToken cancellationToken = default);

        Task<object> GunuKapatAsync(
            int kullaniciId,
            GunuKapatRequest request,
            CancellationToken cancellationToken = default);

        Task<int> GecikenleriTasiAsync(int kullaniciId, CancellationToken cancellationToken = default);

        Task<object> OnemliGunEkleAsync(
            int kullaniciId,
            OnemliGunRequest request,
            CancellationToken cancellationToken = default);

        Task<bool> OnemliGunSilAsync(int kullaniciId, int id, CancellationToken cancellationToken = default);
    }
}
