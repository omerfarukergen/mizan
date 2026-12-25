using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Mizan.Models;
using Mizan.Models.ViewModels;
using Mizan.Services;

namespace Mizan.Tests;

public sealed class ParaSayfaTestleri : IDisposable
{
    private static readonly DateTime BuAy = new(DateTime.Today.Year, DateTime.Today.Month, 1);

    private readonly MizanUygulamasi _app = new();
    public void Dispose() => _app.Dispose();

    private void Ekle(int kullanici, params (string Baslik, decimal Tutar, DateTime Tarih, int? Kategori, string Tur)[] kayitlar) => _app.Db(d =>
    {
        foreach (var k in kayitlar)
            d.Harcamalar.Add(new Harcama { Baslik = k.Baslik, Tutar = k.Tutar, Tarih = k.Tarih, KategoriId = k.Kategori, IslemTuru = k.Tur, KullaniciId = kullanici });
        return d.SaveChanges();
    });

    private async Task<T> Servis<T>(Func<IFinansService, Task<T>> is_)
    {
        using var kapsam = _app.Services.CreateScope();
        return await is_(kapsam.ServiceProvider.GetRequiredService<IFinansService>());
    }

    [Fact]
    public async Task Ozet_secilen_ayi_onceki_ayla_karsilastirir()
    {
        var (_, id) = await _app.KullaniciAcAsync("ali");
        var (_, baska) = await _app.KullaniciAcAsync("veli");
        var gecen = BuAy.AddMonths(-1);
        Ekle(id,
            ("Kahve", 40, gecen, 7, "Gider"), ("Yemek", 60, gecen.AddDays(1), 7, "Gider"), ("Otobus", 30, gecen, 8, "Gider"), ("Pazar", 5, gecen, null, "Gider"),
            ("Kahve", 25, gecen.AddMonths(-1), 7, "Gider"), ("Burs", 500, gecen, 101, "Gelir"), ("Bugun", 9, DateTime.Today, 7, "Gider"));
        Ekle(baska, ("Baskasi", 999, gecen, 7, "Gider"));

        var ozet = await Servis(s => s.OzetAsync(id, gecen, gelirMi: false));

        Assert.Equal((gecen, 500m, 135m, 365m), (ozet.Secili.Ay, ozet.Secili.Gelir, ozet.Secili.Gider, ozet.Secili.Kalan));
        Assert.Equal([(7, 100m, 25m), (8, 30m, 0m), (0, 5m, 0m)], ozet.Kategoriler.Select(k => (k.Kategori?.Id ?? 0, k.Tutar, k.GecenAy)));
        Assert.Equal("Yemek", ozet.EnBuyuk!.Baslik);
        Assert.Equal(DateTime.DaysInMonth(gecen.Year, gecen.Month) - 2, ozet.HarcamasizGun);
        Assert.Equal(6, ozet.Aylar.Count);
        Assert.Equal(9m, ozet.BuAy.Gider);

        var gelir = await Servis(s => s.OzetAsync(id, gecen, gelirMi: true));
        Assert.Equal([(101, 500m)], gelir.Kategoriler.Select(k => (k.Kategori!.Id, k.Tutar)));
        Assert.Equal(BuAy, (await Servis(s => s.OzetAsync(id, BuAy.AddYears(-3), false))).Secili.Ay);
    }

    [Fact]
    public async Task Bugune_ekle_yalniz_elle_tekrar_girilenleri_onerir()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        Ekle(id, ("Kahve", 40, BuAy, 7, "Gider"), ("kahve ", 45, BuAy.AddDays(-3), 7, "Gider"), ("Tek", 10, BuAy, null, "Gider"));
        _app.Db(d =>
        {
            var kural = new TekrarEdenIslem { Baslik = "Kira", Tutar = 100, IslemGunu = 1, SonIslenmeTarihi = DateTime.Today, KullaniciId = id };
            d.TekrarEdenIslemler.Add(kural);
            d.SaveChanges();
            foreach (var ay in new[] { 1, 2 })
                d.Harcamalar.Add(new Harcama { Baslik = "Kira", Tutar = 100, Tarih = BuAy.AddMonths(-ay), TekrarEdenIslemId = kural.Id, KullaniciId = id });
            return d.SaveChanges();
        });

        var onerilen = Assert.Single((await Servis(s => s.OzetAsync(id, null, false))).SikGiderler);
        Assert.Equal(("Kahve", 40m), (onerilen.Baslik, onerilen.Tutar));

        await t.AjaxAsync($"/Harcama/IslemKopyala?id={onerilen.Id}", await t.JetonAsync("/Harcama"));
        var yeni = _app.Db(d => d.Harcamalar.Where(h => h.KullaniciId == id).OrderBy(h => h.Id).Last());
        Assert.Equal(("Kahve", 40m, DateTime.Today), (yeni.Baslik, yeni.Tutar, yeni.Tarih.Date));
    }

    [Fact]
    public async Task Hareketler_suzulur_ve_toplami_suzulene_gore_yazar()
    {
        var (_, id) = await _app.KullaniciAcAsync("ali");
        Ekle(id,
            ("Ilk", 10, new(2026, 3, 1), 7, "Gider"), ("Son gun aksam", 20, new(2026, 3, 31, 21, 0, 0), 7, "Gider"),
            ("Ertesi ay", 40, new(2026, 4, 1), 7, "Gider"), ("Mart bursu", 300, new(2026, 3, 9), 101, "Gelir"));

        var mart = await Servis(s => s.HareketlerAsync(id, new(null, null, null, new(2026, 3, 1), new(2026, 3, 31)), 1));
        Assert.Equal(["Son gun aksam", "Mart bursu", "Ilk"], mart.Kayitlar.Items.Select(h => h.Baslik));
        Assert.Equal((300m, 30m, 3), (mart.Gelir, mart.Gider, mart.Kayitlar.TotalCount));
        Assert.Equal([7, 101], mart.Kategoriler.Select(k => k.Id).Order());

        // Olmayan sayfa istenirse son sayfa gelir
        Assert.Equal((1, 4), await Servis(async s => { var h = await s.HareketlerAsync(id, new(null, null, null, null, null), 9); return (h.Kayitlar.CurrentPage, h.Kayitlar.Items.Count); }));
    }

    [Theory]
    [InlineData("/Harcama/Index", "<h1>Finans</h1>")]
    [InlineData("/Harcama/Index?tur=gelir", "<h1>Finans</h1>")]
    [InlineData("/Harcama/Index?tab=hareketler", "<h1>Hareketler</h1>")]
    [InlineData("/Harcama/Index?islemTuru=Gider", "<h1>Hareketler</h1>")]
    [InlineData("/Harcama/Index?kategoriId=7&islemTuru=Gider", "<h1>Hareketler</h1>")]
    [InlineData("/Harcama/Index?tab=tekrar", "<h1>Sabit ödemeler</h1>")]
    [InlineData("/Harcama/Index?tab=butce", "<h1>Bütçe</h1>")]
    public async Task Adresler_dogru_sayfayi_acar(string adres, string baslik)
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        Ekle(id, ("Kahve", 40, DateTime.Today, 7, "Gider"));
        Assert.Contains(baslik, WebUtility.HtmlDecode(await t.MetinAsync(adres)));
    }

    [Fact]
    public async Task Pencereden_eklenen_kayit_acik_sayfaya_doner()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        var yanit = await t.FormGonderAsync("/Harcama?tab=hareketler", "/Harcama/Olustur?tab=hareketler",
            ("Baslik", "Kitap"), ("Tutar", "149.99"), ("Tarih", "2026-12-23"), ("IslemTuru", "Gider"), ("KategoriId", "9"));

        Assert.EndsWith("tab=hareketler", yanit.Headers.Location!.OriginalString);
        Assert.Equal((149.99m, 9), _app.Db(d => d.Harcamalar.Where(h => h.KullaniciId == id).Select(h => new ValueTuple<decimal, int?>(h.Tutar, h.KategoriId)).Single()));
    }

    [Fact]
    public async Task Kendi_kategorisi_silinince_kayitlari_kalir_ortak_kategori_silinmez()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        var kendi = _app.Db(d => { var k = new Kategori { KategoriAdi = "Spor", Tur = "Harcama", KullaniciId = id }; d.Kategoriler.Add(k); d.SaveChanges(); return k.Id; });
        Ekle(id, ("Salon", 70, DateTime.Today, kendi, "Gider"));
        var jeton = await t.JetonAsync("/Harcama?tab=butce");

        await t.AjaxAsync($"/Harcama/OzelKategoriSil?id={kendi}", jeton);
        await t.AjaxAsync("/Harcama/OzelKategoriSil?id=7", jeton);

        var butce = await Servis(s => s.ButceAsync(id));
        Assert.Empty(butce.Kendi);
        Assert.Contains(butce.Kategoriler, k => k.Kategori.Id == 7);
        Assert.Equal("Spor", (await Servis(s => s.OzetAsync(id, null, false))).Kategoriler.Single().Kategori!.KategoriAdi);
    }

    [Theory]
    [InlineData("Ev kirası", "🏠")]
    [InlineData("Sevgililer günü", null)]
    [InlineData("Sushi", null)]
    [InlineData("Su, elektrik", "⚡")]
    [InlineData("Kahveler", "☕")]
    public void Simge_kisa_kelimeyi_baska_kelimenin_icinde_aramaz(string baslik, string? beklenen) =>
        Assert.Equal(beklenen, IkonEslestirmeHelper.TahminEt(baslik));

    [Fact]
    public void Turkce_ekler_dogru_yazilir()
    {
        Assert.Equal(["1’i", "2’si", "3’ü", "6’sı", "9’u", "10’u", "16’sı", "20’si", "29’u", "30’u", "31’i"],
            new[] { 1, 2, 3, 6, 9, 10, 16, 20, 29, 30, 31 }.Select(BicimHelper.AyinGunu));
        Assert.Equal(["Ocakta", "Şubatta", "Martta", "Nisanda", "Mayısta", "Haziranda", "Temmuzda", "Ağustosta", "Eylülde", "Ekimde", "Kasımda", "Aralıkta"],
            Enumerable.Range(1, 12).Select(a => BicimHelper.AyIcinde(new DateTime(2026, a, 1))));
    }
}
