using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;

namespace Mizan.Services
{
    /// <summary>
    /// wwwroot içinden yalnızca sitenin kendi dosyalarını (stil, betik, yazı tipi, ikon) herkese açar.
    /// Yüklenen fiş, not ve profil görselleri aynı klasörde durur ama buradan verilmez; sahibine GorselController verir.
    /// </summary>
    public sealed class StatikDosyaSaglayici(string webKoku) : IFileProvider
    {
        private static readonly string[] AcikYollar = ["css", "js", "fonts", "favicon.ico"];

        private readonly string _kok = Path.GetFullPath(webKoku);
        private readonly PhysicalFileProvider _dosyalar = new(webKoku);

        public IFileInfo GetFileInfo(string subpath)
        {
            var dosya = _dosyalar.GetFileInfo(subpath);

            // Karar istenen metne değil diskteki gerçek yola bakar; "//FisImages", "FisImages." gibi yazımlar işe yaramaz
            var ilkParca = dosya.PhysicalPath is { } yol
                ? Path.GetRelativePath(_kok, Path.GetFullPath(yol)).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)[0]
                : null;

            return AcikYollar.Contains(ilkParca, StringComparer.OrdinalIgnoreCase) ? dosya : new NotFoundFileInfo(subpath);
        }

        public IDirectoryContents GetDirectoryContents(string subpath) => NotFoundDirectoryContents.Singleton;

        public IChangeToken Watch(string filter) => _dosyalar.Watch(filter);
    }
}
