using Microsoft.AspNetCore.Http;

namespace Mizan.Services
{
    /// <summary>
    /// Yüklenen görseller için uzantı, dosya boyutu, magic bytes (gerçek dosya imzası)
    /// ve Guid tabanlı güvenli dosya adı doğrulaması yapar.
    /// </summary>
    public static class DosyaDogrulamaHelper
    {
        private static readonly string[] TemelUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
        private static readonly string[] GorselKlasorleri = { "FisImages", "NotImages", "ProfileImages" };
        private static readonly string[] GifDahilUzantilar = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

        public static async Task<(bool Basarili, string YolVeyaHata)> GuvenliGorselKaydetAsync(
            IFormFile dosya,
            string webRootPath,
            string hedefAltKlasor,
            long maxBoyutByte,
            bool gifIzinli = false,
            CancellationToken cancellationToken = default)
        {
            if (dosya == null || dosya.Length <= 0)
                return (false, "Yüklenecek dosya boş veya geçersiz.");

            var maxMb = Math.Max(1, (int)Math.Round(maxBoyutByte / (1024d * 1024d)));
            if (dosya.Length > maxBoyutByte)
                return (false, $"Dosya boyutu en fazla {maxMb} MB olabilir.");

            var uzanti = Path.GetExtension(dosya.FileName ?? string.Empty).ToLowerInvariant();
            var izinli = gifIzinli ? GifDahilUzantilar : TemelUzantilar;

            if (string.IsNullOrEmpty(uzanti) || !izinli.Contains(uzanti))
            {
                var izinMetni = gifIzinli ? "JPG, PNG, WEBP veya GIF" : "JPG, PNG veya WEBP";
                return (false, $"Sadece {izinMetni} formatında görsel yüklenebilir.");
            }

            // Magic bytes (dosya başlığı imzası) kontrolü
            var imzaGecerli = await MagicBytesDogrulaAsync(dosya, uzanti, gifIzinli, cancellationToken);
            if (!imzaGecerli)
            {
                return (false, "Dosya içeriği seçilen görsel formatıyla eşleşmiyor veya bozuk.");
            }

            // Path traversal önlemi: yalnızca doğrulanmış alt klasör + Guid + küçük harf uzantı
            var temizAltKlasor = hedefAltKlasor.Trim('/', '\\');
            var hedefKlasor = Path.Combine(webRootPath, temizAltKlasor);
            Directory.CreateDirectory(hedefKlasor);

            var benzersizAd = $"{Guid.NewGuid():N}{uzanti}";
            var tamYol = Path.Combine(hedefKlasor, benzersizAd);

            await using var stream = new FileStream(tamYol, FileMode.Create, FileAccess.Write, FileShare.None);
            await dosya.CopyToAsync(stream, cancellationToken);

            return (true, $"/{temizAltKlasor}/{benzersizAd}");
        }

        /// <summary>
        /// Yüklenmiş bir görseli siler. Yalnızca görsel klasörlerinin doğrudan içindeki dosyalara izin verilir;
        /// "../" içeren veya mutlak yollar sessizce yok sayılır.
        /// </summary>
        public static void GuvenliGorselSil(string webRootPath, string? goreceliYol)
        {
            if (string.IsNullOrWhiteSpace(goreceliYol)) return;

            try
            {
                var tamYol = Path.GetFullPath(Path.Combine(webRootPath, goreceliYol.TrimStart('/', '\\')));
                var klasor = Path.GetDirectoryName(tamYol);
                var izinli = GorselKlasorleri.Any(k => string.Equals(
                    klasor,
                    Path.GetFullPath(Path.Combine(webRootPath, k)),
                    StringComparison.OrdinalIgnoreCase));

                if (izinli && File.Exists(tamYol)) File.Delete(tamYol);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                // Dosya silinirken oluşabilecek I/O hataları işlemi kesmesin
            }
        }

        private static async Task<bool> MagicBytesDogrulaAsync(
            IFormFile dosya,
            string uzanti,
            bool gifIzinli,
            CancellationToken cancellationToken)
        {
            var header = new byte[12];
            int okunan = 0;

            await using (var stream = dosya.OpenReadStream())
            {
                while (okunan < header.Length)
                {
                    var n = await stream.ReadAsync(header.AsMemory(okunan, header.Length - okunan), cancellationToken);
                    if (n == 0) break;
                    okunan += n;
                }
            }

            if (okunan < 3) return false;

            return uzanti switch
            {
                // JPEG: FF D8 FF
                ".jpg" or ".jpeg" =>
                    okunan >= 3 &&
                    header[0] == 0xFF &&
                    header[1] == 0xD8 &&
                    header[2] == 0xFF,

                // PNG: 89 50 4E 47 0D 0A 1A 0A
                ".png" =>
                    okunan >= 8 &&
                    header[0] == 0x89 &&
                    header[1] == 0x50 &&
                    header[2] == 0x4E &&
                    header[3] == 0x47 &&
                    header[4] == 0x0D &&
                    header[5] == 0x0A &&
                    header[6] == 0x1A &&
                    header[7] == 0x0A,

                // WebP: RIFF....WEBP
                ".webp" =>
                    okunan >= 12 &&
                    header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                    header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,

                // GIF: GIF87a veya GIF89a (yalnızca gifIzinli ise)
                ".gif" when gifIzinli =>
                    okunan >= 6 &&
                    header[0] == 0x47 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x38 &&
                    (header[4] == 0x37 || header[4] == 0x39) &&
                    header[5] == 0x61,

                _ => false
            };
        }
    }
}
