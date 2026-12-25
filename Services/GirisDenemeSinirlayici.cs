using Microsoft.Extensions.Caching.Memory;

namespace Mizan.Services
{
    /// <summary>
    /// Parola tahmin saldırılarını yavaşlatmak için giriş denemelerini bellekte sayar.
    /// Aynı adresten bir hesaba 5, toplamda 20 denemeden sonra 5 dakikalık pencere dolana kadar giriş kapanır.
    /// </summary>
    public class GirisDenemeSinirlayici
    {
        public const int HesapSiniri = 5;
        public const int AdresSiniri = 20;
        public const int TestEpostasiSiniri = 3;
        public static readonly TimeSpan Pencere = TimeSpan.FromMinutes(5);

        private readonly IMemoryCache _cache;
        private readonly object _kilit = new();

        public GirisDenemeSinirlayici(IMemoryCache cache)
        {
            _cache = cache;
        }

        /// <summary>
        /// Denemeyi parola kontrolünden önce sayar; böylece eşzamanlı istekler sınırı aşamaz.
        /// </summary>
        public bool DenemeyeIzinVar(string? adres, string kullaniciAdi)
        {
            lock (_kilit)
            {
                return Artir(AdresAnahtari(adres)) <= AdresSiniri
                    && Artir(HesapAnahtari(adres, kullaniciAdi)) <= HesapSiniri;
            }
        }

        /// <summary>
        /// Başarılı girişte yalnızca o hesabın sayacını sıfırlar (adres sayacı bilerek korunur).
        /// </summary>
        public void HesabiSifirla(string? adres, string kullaniciAdi)
        {
            lock (_kilit)
            {
                _cache.Remove(HesapAnahtari(adres, kullaniciAdi));
            }
        }

        /// <summary>Adres doğrulanmadığı için test e-postasıyla başkasının kutusu doldurulamasın.</summary>
        public bool TestEpostasinaIzinVar(int kullaniciId)
        {
            lock (_kilit)
            {
                return Artir($"testeposta:{kullaniciId}") <= TestEpostasiSiniri;
            }
        }

        private int Artir(string anahtar)
        {
            var sayac = _cache.GetOrCreate(anahtar, kayit =>
            {
                kayit.AbsoluteExpirationRelativeToNow = Pencere;
                return new Sayac();
            })!;

            return ++sayac.Deger;
        }

        private static string AdresAnahtari(string? adres) => $"giris:adres:{adres}";

        private static string HesapAnahtari(string? adres, string kullaniciAdi) =>
            $"giris:hesap:{adres}:{kullaniciAdi.Trim().ToUpperInvariant()}";

        private sealed class Sayac
        {
            public int Deger;
        }
    }
}
