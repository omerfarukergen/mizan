using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Mizan.Services;

namespace Mizan.Tests;

/// <summary>Gemini anahtarı yokken çalışan yerel asistanın cümleleri doğru okuduğunu dener.</summary>
public class YerelAsistanTestleri
{
    private static async Task<List<Models.ViewModels.AsistanIslemDto>> OkuAsync(string mesaj)
    {
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        return (await new YerelAsistanService(null!).MesajAnalizEtAsync(mesaj)).Islemler;
    }

    private static string Gun(int fark) => DateTime.Today.AddDays(fark).ToString("yyyy-MM-dd");

    [Theory]
    [InlineData("market 1500 TL", 1500, "Market")]
    [InlineData("market 1.500 TL", 1500, "Market")]
    [InlineData("kira 12.000 TL", 12000, "Kira")]
    [InlineData("kira 12.000,50 TL", 12000.50, "Kira")]
    [InlineData("araba 1.250.000 TL", 1250000, "Araba")]
    [InlineData("kahve 165,50 TL", 165.50, "Kahve")]
    [InlineData("kahve 165.5 lira", 165.5, "Kahve")]
    [InlineData("kahve 150 ₺", 150, "Kahve")]
    [InlineData("kira 12 bin TL", 12000, "Kira")]
    [InlineData("kira 12.000", 12000, "Kira")]
    [InlineData("kahve 90", 90, "Kahve")]
    public async Task Tutar_binlik_ayrac_ve_kurusla_dogru_okunur(string mesaj, double tutar, string baslik)
    {
        var islem = Assert.Single(await OkuAsync(mesaj));
        Assert.Equal(((decimal)tutar, baslik, "Harcama"), (islem.Tutar, islem.Baslik, islem.Tur));
    }

    [Theory]
    [InlineData("bugün ne işim var", "GorevListe")]
    [InlineData("yarın toplantı var mı", "GorevListe")]
    [InlineData("alışkanlıklarım nasıl", "AliskanlikDurum")]
    [InlineData("Bu ay ne kadar harcadım?", "HarcamaToplam")]
    [InlineData("yarın annemi ara", null)]
    [InlineData("bugün nane al", null)]
    [InlineData("yarın ne alacağımı yazmamı hatırlat", null)]
    public async Task Soru_yeni_is_sanilmaz(string mesaj, string? sorguTipi)
    {
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        using var app = new MizanUygulamasi();
        var (_, id) = await app.KullaniciAcAsync("ali");
        using var kapsam = app.Services.CreateScope();
        var yanit = await kapsam.ServiceProvider.GetRequiredService<YerelAsistanService>().MesajAnalizEtAsync(mesaj, id);
        Assert.Equal(sorguTipi, yanit.SorguParam?.SorguTipi);
        Assert.Equal(sorguTipi == null ? 1 : 0, yanit.Islemler.Count);
    }

    [Theory]
    [InlineData("bugün ne işim var", "Geciken,Bugünkü,Biten")]
    [InlineData("yarın ne işim var", "Yarınki")]
    public async Task Gecikmis_acik_is_bugunun_isleri_arasinda_sayilir(string mesaj, string beklenen)
    {
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        using var app = new MizanUygulamasi();
        var (_, id) = await app.KullaniciAcAsync("ali");
        app.Db(d =>
        {
            Models.Gorev Is(string ad, int gun, bool bitti = false) => new() { Baslik = ad, SonTarih = DateTime.Today.AddDays(gun), TamamlandiMi = bitti, KullaniciId = id };
            d.Gorevler.AddRange(Is("Geciken", -3), Is("Eski biten", -3, true), Is("Bugünkü", 0), Is("Biten", 0, true), Is("Yarınki", 1));
            return d.SaveChanges();
        });
        using var kapsam = app.Services.CreateScope();
        var yanit = await kapsam.ServiceProvider.GetRequiredService<YerelAsistanService>().MesajAnalizEtAsync(mesaj, id);
        Assert.Equal(beklenen, string.Join(",", yanit.SorguYanit!.Ogeler.Select(o => o.Baslik)));
    }

    [Fact]
    public async Task Virgulle_ayrilan_kayitlar_ayri_okunur()
    {
        var islemler = await OkuAsync("kahve 165,50 TL, market 1.500 TL");
        Assert.Equal([165.50m, 1500m], islemler.Select(i => i.Tutar!.Value));
    }

    [Theory]
    [InlineData("Bursa otobüs bileti 300 TL", "Harcama", "Ulaşım")]
    [InlineData("bursum 4500 TL yattı", "Gelir", "Burs")]
    [InlineData("burs 4.500 TL", "Gelir", "Burs")]
    public async Task Sehir_adi_burs_geliri_sanilmaz(string mesaj, string tur, string kategori)
    {
        var islem = Assert.Single(await OkuAsync(mesaj));
        Assert.Equal((tur, kategori), (islem.Tur, islem.KategoriAdi));
    }

    [Theory]
    [InlineData("dünya klasikleri kitabı 100 TL", 0)]
    [InlineData("dün kahve 100 TL", -1)]
    public async Task Dun_yalniz_ayri_sozcukken_tarihi_degistirir(string mesaj, int fark) =>
        Assert.Equal(Gun(fark), Assert.Single(await OkuAsync(mesaj)).Tarih);

    [Theory]
    [InlineData("cumartesi spor yap", DayOfWeek.Saturday, "Spor yap")]
    [InlineData("cuma sunum hazırla", DayOfWeek.Friday, "Sunum hazırla")]
    [InlineData("cumaya kadar raporu bitir", DayOfWeek.Friday, "Raporu bitir")]
    [InlineData("pazartesi günü faturayı öde", DayOfWeek.Monday, "Faturayı öde")]
    [InlineData("pazar kitap oku", DayOfWeek.Sunday, "Kitap oku")]
    [InlineData("salı akşamı raporu bitir", DayOfWeek.Tuesday, "Raporu bitir")]
    public async Task Gun_adlari_birbirine_karismaz(string mesaj, DayOfWeek gun, string baslik)
    {
        var islem = Assert.Single(await OkuAsync(mesaj));
        var tarih = DateTime.ParseExact(islem.Tarih!, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        Assert.Equal((gun, baslik, "Gorev"), (tarih.DayOfWeek, islem.Baslik, islem.Tur));
        Assert.InRange((tarih - DateTime.Today).Days, 1, 7);
    }

    [Theory]
    [InlineData("pazarlama sunumu hazırla", 0, "Pazarlama sunumu hazırla")]
    [InlineData("yarın bankaya git", 1, "Bankaya git")]
    public async Task Gun_adina_benzeyen_sozcuk_tarih_sayilmaz(string mesaj, int fark, string baslik)
    {
        var islem = Assert.Single(await OkuAsync(mesaj));
        Assert.Equal((Gun(fark), baslik), (islem.Tarih, islem.Baslik));
    }
}
