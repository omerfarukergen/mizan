using Mizan.Controllers;
using Mizan.Models;
using Mizan.Models.ViewModels;

namespace Mizan.Services
{
    public interface IFinansService
    {
        Task<FinansIndexViewModel> FinansPaneliGetirAsync(
            int kullaniciId,
            string? tab,
            string? islemTuru,
            string? arama,
            int? kategoriId,
            DateTime? baslangic,
            DateTime? bitis,
            int sayfa,
            CancellationToken cancellationToken = default);

        Task<(byte[] Icerik, string DosyaAdi)> CsvOlusturAsync(
            int kullaniciId,
            string? islemTuru,
            string? arama,
            int? kategoriId,
            DateTime? baslangic,
            DateTime? bitis,
            CancellationToken cancellationToken = default);

        Task<List<Kategori>> FinansKategorileriniGetirAsync(int kullaniciId, CancellationToken cancellationToken = default);

        Task<string> IslemOlusturAsync(
            int kullaniciId,
            Harcama model,
            bool tekrarEdenOlsun,
            string? periyot,
            int? islemGunu,
            bool buDonemIsle,
            CancellationToken cancellationToken = default);

        Task<Harcama?> IslemGetirAsync(int kullaniciId, int id, CancellationToken cancellationToken = default);

        Task<bool> IslemGuncelleAsync(
            int kullaniciId,
            int id,
            Harcama model,
            string? yeniFisResmiYolu,
            CancellationToken cancellationToken = default);

        Task<bool> IslemSilAsync(int kullaniciId, int id, CancellationToken cancellationToken = default);

        Task<(bool Basarili, string Mesaj)> HizliIslemEkleAsync(
            int kullaniciId,
            HizliFinansIslemRequest request,
            CancellationToken cancellationToken = default);

        Task<(bool Basarili, int Id, string Baslik, string? Hata)> IslemKopyalaAsync(
            int kullaniciId,
            int id,
            CancellationToken cancellationToken = default);

        Task<(bool Basarili, int Id, string Baslik, decimal Tutar, string? Hata)> HizliTekrarEkleAsync(
            int kullaniciId,
            HizliTekrarHarcamaRequest request,
            CancellationToken cancellationToken = default);

        Task<(bool Basarili, Kategori? Kategori, string? Hata)> OzelKategoriEkleAsync(
            int kullaniciId,
            OzelKategoriEkleRequest request,
            CancellationToken cancellationToken = default);

        Task<bool> OzelKategoriSilAsync(int kullaniciId, int id, CancellationToken cancellationToken = default);

        Task<(bool Basarili, string Mesaj)> TekrarEkleAsync(
            int kullaniciId,
            TekrarEdenIslem model,
            CancellationToken cancellationToken = default);

        Task<(bool Basarili, bool AktifMi)> TekrarAktifToggleAsync(
            int kullaniciId,
            int id,
            CancellationToken cancellationToken = default);

        Task<bool> TekrarSilAsync(int kullaniciId, int id, CancellationToken cancellationToken = default);

        Task<string?> ButceLimitiGuncelleAsync(
            int kullaniciId,
            int kategoriId,
            decimal? aylikLimit,
            CancellationToken cancellationToken = default);

        Task<(bool Basarili, string Mesaj)> HedefEkleAsync(
            int kullaniciId,
            FinansHedef model,
            CancellationToken cancellationToken = default);

        Task<(bool Basarili, decimal BirikenTutar, decimal HedefTutar, int Yuzde, string? Hata)> HedefParaEkleAsync(
            int kullaniciId,
            int id,
            decimal tutar,
            CancellationToken cancellationToken = default);

        Task<bool> HedefSilAsync(int kullaniciId, int id, CancellationToken cancellationToken = default);
    }
}
