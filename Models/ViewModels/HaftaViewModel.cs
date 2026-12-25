namespace Mizan.Models.ViewModels
{
    /// <summary>Bugün ekranı: bu haftanın pazartesisinden başlayan iki hafta, para durumu ve yaklaşanlar.</summary>
    public class HaftaViewModel
    {
        public DateTime Bugun { get; set; } = DateTime.Today;
        public DateTime AcikGun { get; set; }
        public string ParaBirimi { get; set; } = "₺";

        public List<HaftaGunu> Gunler { get; set; } = new();
        /// <summary>Son tarihi geçmiş açık işler; bugünün altında gösterilir.</summary>
        public List<Gorev> Gecikenler { get; set; } = new();
        public List<HaftaOgesi> Yaklasanlar { get; set; } = new();
        public List<AliskanlikBugunDto> Aliskanliklar { get; set; } = new();
        public GunlukPay Pay { get; set; } = new();
        public GunSonuOzeti? Kapanis { get; set; }

        public int OdakDakika { get; set; }
        public int TarihsizGorevSayisi { get; set; }
        public int GelenKutusuSayisi { get; set; }
    }

    public class HaftaGunu
    {
        public DateTime Tarih { get; set; }
        public List<Gorev> Isler { get; set; } = new();
        public List<HaftaOgesi> Kayitlar { get; set; } = new();
        /// <summary>O gün yazılan ya da değişen notlar; yalnız Takvim doldurur.</summary>
        public List<GunNotu> Notlar { get; set; } = new();

        /// <summary>Günün altındaki noktalar: açık işler, sonra kayıtlar ve notlar.</summary>
        public IEnumerable<string> Noktalar(DateTime bugun)
        {
            if (Isler.Any(g => !g.TamamlandiMi)) yield return Tarih < bugun ? "kirmizi" : "turuncu";
            foreach (var k in Kayitlar)
                yield return k.Tur switch { OgeTuru.Gelir => "yesil", OgeTuru.SabitOdeme or OgeTuru.Gider => "lacivert", _ => "turkuaz" };
            if (Notlar.Count > 0) yield return "mor";
        }
    }

    public record GunNotu(int Id, string Baslik, DateTime Tarih);

    /// <summary>Takvim: bir ay ve o aydan seçilen gün.</summary>
    public class AyViewModel
    {
        public DateTime Bugun { get; set; }
        public DateTime AyBasi { get; set; }
        public DateTime Gun { get; set; }
        /// <summary>Ayın ilk ve son haftasını tamamlayan komşu günlerle birlikte.</summary>
        public List<HaftaGunu> Gunler { get; set; } = new();
        /// <summary>Ayın bugünden sonraki ödemeleri, önemli günleri ve son başvuruları.</summary>
        public List<HaftaOgesi> Yaklasanlar { get; set; } = new();
        public int OdakDakika { get; set; }
    }

    public enum OgeTuru { Gider, Gelir, SabitOdeme, OnemliGun, SonBasvuru, Is }

    /// <summary>Güne düşen ama işaretlenmeyen kayıt: ödeme, gelir, önemli gün, son başvuru.</summary>
    public class HaftaOgesi
    {
        public OgeTuru Tur { get; set; }
        public DateTime Tarih { get; set; }
        public string Baslik { get; set; } = string.Empty;
        public string? Aciklama { get; set; }
        /// <summary>Gelir artı, gider eksi.</summary>
        public decimal? Tutar { get; set; }
        public string? Url { get; set; }
        public int? OnemliGunId { get; set; }
    }

    public class AliskanlikBugunDto
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public bool BugunTamamlandi { get; set; }
        /// <summary>Bugün dahil son yedi günde kaç gün yapıldı.</summary>
        public int SonYediGun { get; set; }

        /// <summary>Bir alışkanlık Bugün'de, listesinde ve haftalık özette aynı renkte durur.</summary>
        public static string Renk(int sira) => $"var(--{Renkler[sira % Renkler.Length]})";
        private static readonly string[] Renkler = ["mavi", "turuncu", "yesil", "mor", "turkuaz", "kirmizi"];
    }

    public class AliskanliklarViewModel
    {
        public DateTime Bugun { get; set; }
        public List<AliskanlikKarti> Kartlar { get; set; } = new();
        public int SonYediYuzde => (int)Math.Round(100.0 * Kartlar.Sum(k => k.Gunler.Count(g => g > Bugun.AddDays(-7) && g <= Bugun)) / (Kartlar.Count * 7));
    }

    public record AliskanlikKarti(int Id, string Ad, int Hedef, int Seri, int EnUzunSeri, HashSet<DateTime> Gunler);

    /// <summary>Eldeki paradan bir sonraki düzenli gelire kadar düşen günlük tutar.</summary>
    public class GunlukPay
    {
        /// <summary>Sonraki düzenli gelirin günü; düzenli gelir yoksa boş, hesap ay sonuna göre yapılır.</summary>
        public DateTime? GelirTarihi { get; set; }
        public int GunSayisi { get; set; }
        public decimal Eldeki { get; set; }
        public decimal BeklenenOdemeler { get; set; }
        public bool KayitVar { get; set; }
        /// <summary>Aynı dönemin giderleri, büyükten küçüğe; Eldeki ile toplamı dönemin gelirini verir.</summary>
        public List<KategoriPayi> Dagilim { get; set; } = new();

        public decimal Kalan => Eldeki - BeklenenOdemeler;
        /// <summary>Aşağı yuvarlanır, eldekinden fazlası söylenmez.</summary>
        public decimal Gunluk => GunSayisi > 0 ? Math.Floor(Kalan / GunSayisi) : 0;
    }

    public record KategoriPayi(string Ad, decimal Tutar);

    /// <summary>Menüde sayfa adının yanında duran sayılar.</summary>
    public record MenuSayilari(int Bugun, int Gorev);
}
