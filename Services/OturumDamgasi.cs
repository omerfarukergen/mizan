using System.Security.Cryptography;
using System.Text;

namespace Mizan.Services
{
    /// <summary>
    /// Oturum çerezine, giriş anındaki parola hash'inin özetini koyar. Parola değişince özet tutmaz ve eski oturumlar kapanır.
    /// </summary>
    public static class OturumDamgasi
    {
        public const string ClaimTuru = "OturumDamgasi";

        public static string Hesapla(string parolaHash) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(parolaHash)), 0, 16);
    }
}
