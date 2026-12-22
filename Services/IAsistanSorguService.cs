using Mizan.Models.ViewModels;

namespace Mizan.Services
{
    public interface IAsistanSorguService
    {
        Task<AsistanSorguYanitDto> SorgulaAsync(
            int kullaniciId,
            AsistanSorguParamDto param,
            CancellationToken cancellationToken = default);
    }
}
