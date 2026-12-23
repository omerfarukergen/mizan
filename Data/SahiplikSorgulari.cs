using Microsoft.EntityFrameworkCore;
using Mizan.Models;

namespace Mizan.Data
{
    /// <summary>
    /// Formdan gelen kategori/not kimliklerinin gerçekten bu kullanıcıya açık olduğunu doğrular.
    /// Başkasına ait veya var olmayan kimlikler için null döner.
    /// </summary>
    public static class SahiplikSorgulari
    {
        public static async Task<Kategori?> KullanilabilirKategoriAsync(
            this MizanDbContext context,
            int kullaniciId,
            int? kategoriId,
            CancellationToken cancellationToken = default)
        {
            if (!kategoriId.HasValue) return null;

            return await context.Kategoriler
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    k => k.Id == kategoriId.Value && (k.KullaniciId == null || k.KullaniciId == kullaniciId),
                    cancellationToken);
        }

        public static async Task<int?> KullanilabilirKategoriIdAsync(
            this MizanDbContext context,
            int kullaniciId,
            int? kategoriId,
            CancellationToken cancellationToken = default)
        {
            var kategori = await context.KullanilabilirKategoriAsync(kullaniciId, kategoriId, cancellationToken);
            return kategori?.Id;
        }

        public static async Task<int?> KullaniciNotIdAsync(
            this MizanDbContext context,
            int kullaniciId,
            int? notId,
            CancellationToken cancellationToken = default)
        {
            if (!notId.HasValue) return null;

            var benimMi = await context.Notlar
                .AnyAsync(n => n.Id == notId.Value && n.KullaniciId == kullaniciId, cancellationToken);
            return benimMi ? notId : null;
        }
    }
}
