using Mizan.Controllers;
using Mizan.Models.ViewModels;

namespace Mizan.Services
{
    public interface IPanelService
    {
        Task<AjandaIndexViewModel> PanelVerisiGetirAsync(
            int kullaniciId,
            string? fallbackAdSoyad,
            CancellationToken cancellationToken = default);

        Task<object> HizliAraAsync(int kullaniciId, string? q, CancellationToken cancellationToken = default);

        Task<object> AsistanaSorAsync(int kullaniciId, string mesaj, CancellationToken cancellationToken = default);

        Task<object> AsistanIslemKaydetAsync(
            int kullaniciId,
            AsistanIslemDto request,
            CancellationToken cancellationToken = default);

        Task<object> HizliHarcamaKaydetAsync(
            int kullaniciId,
            HizliHarcamaRequest request,
            CancellationToken cancellationToken = default);

        Task<object> HizliGorevKaydetAsync(
            int kullaniciId,
            HizliGorevRequest request,
            CancellationToken cancellationToken = default);

        Task<object> GunuKapatAsync(
            int kullaniciId,
            GunuKapatRequest request,
            CancellationToken cancellationToken = default);

        Task<object> OnemliGunEkleAsync(
            int kullaniciId,
            OnemliGunRequest request,
            CancellationToken cancellationToken = default);

        Task<bool> OnemliGunSilAsync(int kullaniciId, int id, CancellationToken cancellationToken = default);
    }
}
