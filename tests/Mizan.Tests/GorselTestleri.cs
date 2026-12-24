using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Mizan.Services;

namespace Mizan.Tests;

public sealed class GorselTestleri : IDisposable
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0, 1, 2, 3];

    private readonly MizanUygulamasi _app = new();
    public void Dispose() => _app.Dispose();

    private string[] Dosyalar(string klasor)
    {
        var yol = Path.Combine(_app.WebKoku, klasor);
        return Directory.Exists(yol) ? Directory.GetFiles(yol).Select(d => $"/{klasor}/{Path.GetFileName(d)}").ToArray() : [];
    }

    private static Task<HttpResponseMessage> FisliGiderAsync(Tarayici t, string sayfa, string aksiyon, string baslik, string tutar = "10") =>
        t.DosyaliFormGonderAsync(sayfa, aksiyon, ("fisResmi", "fis.png", Png),
            ("Baslik", baslik), ("Tutar", tutar), ("Tarih", "2026-12-23"), ("IslemTuru", "Gider"));

    [Fact]
    public async Task Fis_gorselini_yalniz_sahibi_acar()
    {
        var (ali, id) = await _app.KullaniciAcAsync("ali");
        var (veli, _) = await _app.KullaniciAcAsync("veli");
        await FisliGiderAsync(ali, "/Harcama/Olustur", "/Harcama/Olustur", "Kahve");
        var yol = _app.Db(d => d.Harcamalar.Single(h => h.KullaniciId == id).FisResmiYolu)!;

        var yanit = await ali.GetAsync(yol);
        Assert.Equal((HttpStatusCode.OK, "image/png"), (yanit.StatusCode, yanit.Content.Headers.ContentType!.MediaType));
        Assert.Equal(Png, await yanit.Content.ReadAsByteArrayAsync());

        Assert.Equal(HttpStatusCode.NotFound, (await veli.GetAsync(yol)).StatusCode);
        var girissiz = await _app.YeniTarayici().GetAsync(yol);
        Assert.Equal(HttpStatusCode.Redirect, girissiz.StatusCode);
        Assert.Contains("/Account/Login", girissiz.Headers.Location!.OriginalString);
    }

    [Fact]
    public void Statik_dosya_sunucusu_yuklenen_gorselleri_hicbir_yazimla_vermez()
    {
        foreach (var klasor in new[] { "css", "FisImages", "NotImages" }) Directory.CreateDirectory(Path.Combine(_app.WebKoku, klasor));
        File.WriteAllText(Path.Combine(_app.WebKoku, "css", "a.css"), "x");
        File.WriteAllBytes(Path.Combine(_app.WebKoku, "FisImages", "a.png"), Png);
        var s = new StatikDosyaSaglayici(_app.WebKoku);

        Assert.True(s.GetFileInfo("/css/a.css").Exists);
        foreach (var yol in new[] { "/FisImages/a.png", "//FisImages/a.png", "/fisimages/a.png", "/FisImages\\a.png", "/css/../FisImages/a.png",
                     "/css\\..\\FisImages\\a.png", "/FisImages./a.png", "/FisImages /a.png", "/FISIMA~1/a.png", "/./FisImages/a.png" })
            Assert.False(s.GetFileInfo(yol).Exists, yol);
    }

    [Fact]
    public async Task Fis_degisince_eskisi_silinir_hatali_formda_eskisi_kalir()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        await FisliGiderAsync(t, "/Harcama/Olustur", "/Harcama/Olustur", "Kahve");
        var (kayit, ilk) = _app.Db(d => { var h = d.Harcamalar.Single(x => x.KullaniciId == id); return (h.Id, h.FisResmiYolu!); });
        var duzenle = $"/Harcama/Duzenle/{kayit}";

        await FisliGiderAsync(t, duzenle, duzenle, "Kahve", tutar: "-5");
        Assert.Equal([ilk], Dosyalar("FisImages"));

        await FisliGiderAsync(t, duzenle, duzenle, "Kahve");
        var yeni = _app.Db(d => d.Harcamalar.Single(h => h.Id == kayit).FisResmiYolu)!;
        Assert.NotEqual(ilk, yeni);
        Assert.Equal([yeni], Dosyalar("FisImages"));
    }

    [Fact]
    public async Task Not_kapagi_degisince_ve_kaldirilinca_dosya_diskte_kalmaz()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        await t.DosyaliFormGonderAsync("/Not/Olustur", "/Not/Olustur", ("kapakResmi", "k.png", Png), ("Baslik", "Not"), ("Icerik", "x"));
        var not = _app.Db(d => d.Notlar.Single(n => n.KullaniciId == id));
        Assert.Equal(HttpStatusCode.OK, (await t.GetAsync(not.KapakResmiYolu!)).StatusCode);

        var duzenle = $"/Not/Duzenle/{not.Id}";
        await t.DosyaliFormGonderAsync(duzenle, duzenle, ("kapakResmi", "k2.png", Png), ("Baslik", "Not"), ("Icerik", "x"));
        Assert.Equal([_app.Db(d => d.Notlar.Single(n => n.Id == not.Id).KapakResmiYolu)!], Dosyalar("NotImages"));

        await t.AjaxAsync($"/Not/KapakKaldir?id={not.Id}", await t.JetonAsync(duzenle));
        Assert.Empty(Dosyalar("NotImages"));
    }

    [Fact]
    public async Task Hatali_profil_formu_eski_fotografi_silmez()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        await t.DosyaliFormGonderAsync("/Account/Profil", "/Account/Profil", ("profilResmi", "p.png", Png), ("AdSoyad", "Ali"), ("ParaBirimi", "₺"));
        var ilk = _app.Db(d => d.Kullanicilar.Single(k => k.Id == id).ProfilResmiYolu)!;

        await t.DosyaliFormGonderAsync("/Account/Profil", "/Account/Profil", ("profilResmi", "p.png", Png), ("AdSoyad", ""), ("ParaBirimi", "₺"));
        Assert.Equal([ilk], Dosyalar("ProfileImages"));
        Assert.Equal(HttpStatusCode.OK, (await t.GetAsync(ilk)).StatusCode);
    }

    [Fact]
    public async Task Test_epostasi_ayarsizken_gonderildi_demez()
    {
        var (t, _) = await _app.KullaniciAcAsync("ali");
        await t.FormGonderAsync("/Account/Profil", "/Account/Profil", ("AdSoyad", "Ali"), ("Email", "ali@ornek.test"), ("ParaBirimi", "₺"));
        await t.FormGonderAsync("/Account/Profil", "/Account/TestMailGonder");
        var html = WebUtility.HtmlDecode(await t.MetinAsync("/Account/Profil"));
        Assert.Contains("e-posta ayarı yapılmamış", html);
        Assert.DoesNotContain("adresine gönderildi", html);
    }

    [Fact]
    public async Task Test_epostasinda_ad_temizlenir_ve_sayi_sinirlidir()
    {
        var eposta = new SahteEposta { Calisiyor = true };
        using var app = new MizanUygulamasi();
        using var sahteli = app.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton<IEmailService>(eposta)));
        var t = new Tarayici(sahteli.CreateClient(new() { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") }));
        await t.FormGonderAsync("/Account/Register", "/Account/Register",
            ("AdSoyad", "<b>Ali</b>"), ("KullaniciAdi", "ali"), ("Parola", "guclu-parola-1"), ("ParolaTekrar", "guclu-parola-1"));
        await t.FormGonderAsync("/Account/Profil", "/Account/Profil", ("AdSoyad", "<b>Ali</b>"), ("Email", "ali@ornek.test"), ("ParaBirimi", "₺"));

        for (var i = 0; i < 5; i++) await t.FormGonderAsync("/Account/Profil", "/Account/TestMailGonder");

        Assert.Equal(GirisDenemeSinirlayici.TestEpostasiSiniri, eposta.Deneme);
        Assert.Contains("&lt;b&gt;Ali", eposta.SonIcerik);
        Assert.DoesNotContain("<b>Ali", eposta.SonIcerik);
    }
}
