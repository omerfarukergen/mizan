using Microsoft.Extensions.DependencyInjection;
using Mizan.Data;
using Mizan.Models;
using Mizan.Services;

namespace Mizan.Tests;

public sealed class FinansTestleri : IDisposable
{
    private readonly MizanUygulamasi _app = new();
    public void Dispose() => _app.Dispose();

    [Fact]
    public async Task Tekrar_eden_islem_formunda_kuruslar_dogru_okunur()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");

        await t.FormGonderAsync("/Harcama?tab=tekrar", "/Harcama/TekrarEkle",
            ("Baslik", "Netflix"), ("Tutar", "149.99"), ("IslemTuru", "Gider"), ("Periyot", "Aylik"), ("IslemGunu", "5"));

        Assert.Equal(149.99m, _app.Db(d => d.TekrarEdenIslemler.Single(x => x.KullaniciId == id).Tutar));
    }

    [Fact]
    public async Task Hedef_ve_harcama_formlarinda_kuruslar_dogru_okunur()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");

        await t.FormGonderAsync("/Harcama?tab=butce", "/Harcama/HedefEkle",
            ("Baslik", "Tatil"), ("HedefTutar", "1500.50"), ("BirikenTutar", "10.25"));
        await t.FormGonderAsync("/Harcama/Olustur", "/Harcama/Olustur",
            ("Baslik", "Kahve"), ("Tutar", "149.99"), ("Tarih", "2026-12-23"), ("IslemTuru", "Gider"));

        var h = _app.Db(d => d.FinansHedefleri.Single(x => x.KullaniciId == id));
        Assert.Equal((1500.50m, 10.25m), (h.HedefTutar, h.BirikenTutar));
        Assert.Equal(149.99m, _app.Db(d => d.Harcamalar.Single(x => x.KullaniciId == id).Tutar));
    }

    [Theory]
    [InlineData("Aylik")]
    [InlineData("Haftalik")]
    [InlineData("Yillik")]
    public async Task Bu_donemi_isleme_secilirse_gunu_gecmis_kayit_eklenmez(string periyot)
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");

        // Tarayıcı işaretsiz kutuyu göndermez: buDonemIsle alanı bilerek yok
        await t.FormGonderAsync("/Harcama/Olustur", "/Harcama/Olustur",
            ("Baslik", "Kira"), ("Tutar", "100"), ("Tarih", DateTime.Today.ToString("yyyy-MM-dd")), ("IslemTuru", "Gider"),
            ("tekrarEdenOlsun", "true"), ("periyot", periyot), ("islemGunu", DateTime.Today.Day.ToString()));
        await t.MetinAsync("/Harcama");

        Assert.Equal(1, _app.Db(d => d.TekrarEdenIslemler.Count(x => x.KullaniciId == id)));
        Assert.Equal(0, _app.Db(d => d.Harcamalar.Count(x => x.KullaniciId == id)));
    }

    [Theory]
    [InlineData("Aylik")]
    [InlineData("Haftalik")]
    [InlineData("Yillik")]
    public async Task Bu_donemi_isle_secilirse_tek_kayit_eklenir(string periyot)
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");

        await t.FormGonderAsync("/Harcama/Olustur", "/Harcama/Olustur",
            ("Baslik", "Kira"), ("Tutar", "100"), ("Tarih", DateTime.Today.ToString("yyyy-MM-dd")), ("IslemTuru", "Gider"),
            ("tekrarEdenOlsun", "true"), ("buDonemIsle", "true"), ("periyot", periyot), ("islemGunu", DateTime.Today.Day.ToString()));
        await t.MetinAsync("/Harcama");
        await t.MetinAsync("/Harcama");

        Assert.Equal(1, _app.Db(d => d.Harcamalar.Count(x => x.KullaniciId == id)));
    }

    [Fact]
    public async Task Yillik_odeme_ertesi_ay_degil_ertesi_yil_islenir()
    {
        var (_, id) = await _app.KullaniciAcAsync("ali");
        var bugun = DateTime.Today;
        _app.Db(d =>
        {
            d.TekrarEdenIslemler.Add(Kural("Yillik", bugun.AddMonths(-1).Day, bugun.AddMonths(-1), id, "gecen ay odendi"));
            d.TekrarEdenIslemler.Add(Kural("Yillik", bugun.Day, bugun.AddYears(-1), id, "gecen yil bugun odendi"));
            return d.SaveChanges();
        });

        using var kapsam = _app.Services.CreateScope();
        var servis = kapsam.ServiceProvider.GetRequiredService<ITekrarEdenIslemService>();
        Assert.Equal(1, await servis.GünüGelenleriIsleAsync(id));
        Assert.Equal(0, await servis.GünüGelenleriIsleAsync(id));

        var h = _app.Db(d => d.Harcamalar.Single(x => x.KullaniciId == id));
        Assert.Equal(("gecen yil bugun odendi", bugun), (h.Baslik, h.Tarih));
    }

    [Fact]
    public async Task Ortak_kategorinin_limiti_kullaniciya_ozeldir()
    {
        var (ali, aliId) = await _app.KullaniciAcAsync("ali");
        var (veli, veliId) = await _app.KullaniciAcAsync("veli");
        var kat = _app.Db(d => d.Kategoriler.First(k => k.Tur == "Harcama" && k.KullaniciId == null && k.AylikButceLimiti > 0));

        await ali.FormGonderAsync("/Harcama?tab=butce", "/Harcama/ButceLimitiGuncelle",
            ("kategoriId", kat.Id.ToString()), ("aylikLimit", "7777.5"));

        Assert.Equal(7777.5m, await LimitAsync(aliId, kat.Id));
        Assert.Equal(kat.AylikButceLimiti, await LimitAsync(veliId, kat.Id));
        Assert.Contains("value=\"7777.5\"", await ali.MetinAsync("/Harcama?tab=butce"));
        Assert.DoesNotContain("7777", await veli.MetinAsync("/Harcama?tab=butce"));

        // Limiti silmek de yalnızca o kullanıcıyı etkiler ve ikinci kayıt oluşturmaz
        await ali.FormGonderAsync("/Harcama?tab=butce", "/Harcama/ButceLimitiGuncelle",
            ("kategoriId", kat.Id.ToString()), ("aylikLimit", ""));
        Assert.Null(await LimitAsync(aliId, kat.Id));
        Assert.Equal(kat.AylikButceLimiti, await LimitAsync(veliId, kat.Id));
        Assert.Equal(1, _app.Db(d => d.KullaniciButceLimitleri.Count()));
    }

    [Fact]
    public async Task Butce_uyarisi_kisisel_limite_gore_gonderilir()
    {
        var (_, aliId) = await _app.KullaniciAcAsync("ali");
        var (_, veliId) = await _app.KullaniciAcAsync("veli");
        _app.Db(d =>
        {
            var kat = d.Kategoriler.First(k => k.Tur == "Harcama" && k.KullaniciId == null && k.AylikButceLimiti > 0);
            var tutar = kat.AylikButceLimiti!.Value * 0.9m;
            foreach (var id in new[] { aliId, veliId })
                d.Harcamalar.Add(new Harcama { Baslik = "h", Tutar = tutar, Tarih = DateTime.Today, KategoriId = kat.Id, KullaniciId = id });
            d.KullaniciButceLimitleri.Add(new KullaniciButceLimiti { KullaniciId = aliId, KategoriId = kat.Id, AylikLimit = tutar * 10 });
            return d.SaveChanges();
        });

        using var kapsam = _app.Services.CreateScope();
        await HatirlatmaBackgroundService.FinansBildirimleriniKontrolEtAsync(
            kapsam.ServiceProvider.GetRequiredService<MizanDbContext>(),
            kapsam.ServiceProvider.GetRequiredService<ITekrarEdenIslemService>(),
            CancellationToken.None);

        Assert.False(_app.Db(d => d.Bildirimler.Any(b => b.KullaniciId == aliId && b.Tur == "Butce")));
        Assert.True(_app.Db(d => d.Bildirimler.Any(b => b.KullaniciId == veliId && b.Tur == "Butce")));
    }

    private async Task<decimal?> LimitAsync(int kullaniciId, int kategoriId)
    {
        using var kapsam = _app.Services.CreateScope();
        var panel = await kapsam.ServiceProvider.GetRequiredService<IFinansService>()
            .FinansPaneliGetirAsync(kullaniciId, "butce", null, null, null, null, null, 1);
        return panel.KategoriButceleri.Single(k => k.KategoriId == kategoriId).AylikLimit;
    }

    private static TekrarEdenIslem Kural(string periyot, int gun, DateTime? son, int kullaniciId, string baslik) => new()
    {
        Baslik = baslik, Tutar = 10, Periyot = periyot, IslemGunu = gun, SonIslenmeTarihi = son, KullaniciId = kullaniciId
    };
}
