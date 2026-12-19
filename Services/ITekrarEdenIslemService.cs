using Mizan.Models;

namespace Mizan.Services
{
    public interface ITekrarEdenIslemService
    {
        Task<int> GünüGelenleriIsleAsync(int? kullaniciId = null, CancellationToken cancellationToken = default);
        DateTime SonrakiTarihiHesapla(TekrarEdenIslem islem, DateTime referansTarih);
    }
}
