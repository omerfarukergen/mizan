using System.Net;
using Mizan.Services;

namespace Mizan.Tests;

public sealed class GirisTestleri : IDisposable
{
    private const string Parola = "guclu-parola-1";
    private readonly MizanUygulamasi _app = new();
    public void Dispose() => _app.Dispose();

    private static bool GirisYapildi(HttpResponseMessage y) =>
        y.StatusCode == HttpStatusCode.Redirect && y.Headers.Location!.OriginalString == "/";

    [Fact]
    public async Task Pasif_yapilan_kullanici_aninda_duser()
    {
        var (admin, _) = await _app.KullaniciAcAsync("yonetici", rol: "Admin");
        var (ali, aliId) = await _app.KullaniciAcAsync("ali");
        var aliJeton = await ali.JetonAsync("/Harcama");

        var yanit = await admin.AjaxAsync($"/Account/DurumGuncelle?id={aliId}", await admin.JetonAsync("/Harcama"));
        Assert.Contains("true", await yanit.Content.ReadAsStringAsync());

        // Arka plandaki AJAX isteği 401 almalı ki arayüz "oturum doldu" diyebilsin
        Assert.Equal(HttpStatusCode.Unauthorized, (await ali.AjaxAsync("/Harcama/IslemKopyala?id=1", aliJeton)).StatusCode);

        var sayfa = await ali.GetAsync("/Harcama");
        Assert.Equal(HttpStatusCode.Redirect, sayfa.StatusCode);
        Assert.Contains("/Account/Login", sayfa.Headers.Location!.OriginalString);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/Harcama")).StatusCode);
    }

    [Fact]
    public async Task Parola_degisince_oteki_oturumlar_duser_degistiren_kalir()
    {
        var (telefon, _) = await _app.KullaniciAcAsync("ali");
        var bilgisayar = _app.YeniTarayici();
        await bilgisayar.GirisAsync("ali", Parola);
        Assert.Equal(HttpStatusCode.OK, (await bilgisayar.GetAsync("/Harcama")).StatusCode);

        await telefon.FormGonderAsync("/Account/Profil", "/Account/SifreDegistir",
            ("MevcutParola", Parola), ("YeniParola", "yeni-parola-2"), ("YeniParolaTekrar", "yeni-parola-2"));

        Assert.Equal(HttpStatusCode.OK, (await telefon.GetAsync("/Harcama")).StatusCode);
        Assert.Contains("/Account/Login", (await bilgisayar.GetAsync("/Harcama")).Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task Yetkisi_alinan_admin_yonetim_sayfasini_acamaz()
    {
        var (admin, id) = await _app.KullaniciAcAsync("yonetici", rol: "Admin");
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/Account/Kullanicilar")).StatusCode);

        _app.Db(d => { d.Kullanicilar.Single(k => k.Id == id).Rol = "User"; return d.SaveChanges(); });

        Assert.Equal(HttpStatusCode.Redirect, (await admin.GetAsync("/Account/Kullanicilar")).StatusCode);
    }

    [Fact]
    public async Task Veritabanindaki_hash_parola_yerine_kullanilamaz()
    {
        await _app.KullaniciAcAsync("ali");
        var hash = _app.Db(d => d.Kullanicilar.Single(k => k.KullaniciAdi == "ali").Parola);

        Assert.False(GirisYapildi(await _app.YeniTarayici().GirisAsync("ali", hash)));
        Assert.True(GirisYapildi(await _app.YeniTarayici().GirisAsync("ali", Parola)));
    }

    [Fact]
    public async Task Bes_yanlis_denemeden_sonra_giris_bir_sure_kapanir()
    {
        await _app.KullaniciAcAsync("ali");
        await _app.KullaniciAcAsync("veli");
        var t = _app.YeniTarayici();

        for (var i = 0; i < GirisDenemeSinirlayici.HesapSiniri; i++) await t.GirisAsync("ali", "yanlis-" + i);
        var yanit = await t.GirisAsync("ALI", Parola.ToUpperInvariant());
        Assert.False(GirisYapildi(await t.GirisAsync("ali", Parola)));
        Assert.Contains("fazla giri", WebUtility.HtmlDecode(await yanit.Content.ReadAsStringAsync()));

        Assert.True(GirisYapildi(await _app.YeniTarayici().GirisAsync("veli", Parola)));
    }

    [Fact]
    public async Task Dogru_giris_hesap_sayacini_sifirlar()
    {
        await _app.KullaniciAcAsync("ali");
        for (var tur = 0; tur < 2; tur++)
        {
            for (var i = 0; i < GirisDenemeSinirlayici.HesapSiniri - 1; i++) await _app.YeniTarayici().GirisAsync("ali", "yanlis");
            Assert.True(GirisYapildi(await _app.YeniTarayici().GirisAsync("ali", Parola)));
        }
    }

    [Fact]
    public async Task Ayni_adresten_cok_hesap_denenirse_adres_kapanir()
    {
        await _app.KullaniciAcAsync("ali");
        var t = _app.YeniTarayici();
        for (var i = 0; i < GirisDenemeSinirlayici.AdresSiniri; i++) await t.GirisAsync("hesap" + i, "yanlis");
        Assert.False(GirisYapildi(await t.GirisAsync("ali", Parola)));
    }

    [Fact]
    public async Task Varsayilan_parola_yayindaki_sitede_kapalidir()
    {
        var t = _app.YeniTarayici();
        var yanit = await t.GirisAsync("admin", "1234");
        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await t.GetAsync("/Harcama")).StatusCode);
        Assert.DoesNotContain("1234", await t.MetinAsync("/Account/Login"));
    }

    [Fact]
    public async Task Varsayilan_parola_gelistirmede_degistirilmeden_devam_edilemez()
    {
        using var app = new MizanUygulamasi("Development");
        var t = app.YeniTarayici();

        Assert.Equal("/Account/Profil", (await t.GirisAsync("admin", "1234")).Headers.Location!.OriginalString);
        Assert.Equal("/Account/Profil", (await t.GetAsync("/Harcama")).Headers.Location!.OriginalString);
        Assert.Equal("/Account/Profil", (await t.GetAsync("/Account/Kullanicilar")).Headers.Location!.OriginalString);
        Assert.Equal(HttpStatusCode.Forbidden, (await t.AjaxAsync("/Harcama/IslemKopyala?id=1", await t.JetonAsync("/Account/Profil"))).StatusCode);

        // Açılmayacak sekmeler görünmemeli, az önce yazılan parola yeniden sorulmamalı
        var ekran = WebUtility.HtmlDecode(await t.MetinAsync("/Account/Profil"));
        Assert.Contains("<h1>Yeni parolanı belirle</h1>", ekran);
        Assert.DoesNotContain("href=\"/Gorev", ekran);
        Assert.DoesNotContain("MevcutParola", ekran);
        Assert.DoesNotContain("Verilerin", ekran);

        // Profili kaydetmek zorunluluğu kaldırmamalı, kısa parola kabul edilmemeli
        await t.AjaxAsync("/Account/Profil?AdSoyad=Yönetici&ParaBirimi=₺", await t.JetonAsync("/Account/Profil"));
        Assert.Equal("Yönetici", app.Db(d => d.Kullanicilar.Single(k => k.KullaniciAdi == "admin").AdSoyad));
        await t.FormGonderAsync("/Account/Profil", "/Account/SifreDegistir",
            ("YeniParola", "1234"), ("YeniParolaTekrar", "1234"));
        Assert.Contains("Parola değişmedi.", WebUtility.HtmlDecode(await t.MetinAsync("/Account/Profil")));
        Assert.Equal(HttpStatusCode.Redirect, (await t.GetAsync("/Harcama")).StatusCode);

        var degisti = await t.FormGonderAsync("/Account/Profil", "/Account/SifreDegistir",
            ("YeniParola", Parola), ("YeniParolaTekrar", Parola));
        Assert.Equal("/", degisti.Headers.Location!.OriginalString);
        Assert.Equal(HttpStatusCode.OK, (await t.GetAsync("/Harcama")).StatusCode);
        var hesap = await t.MetinAsync("/Account/Profil");
        Assert.Contains("<h1>Hesap</h1>", hesap);
        Assert.Contains("href=\"/Gorev", hesap);

        // Kilit kalkınca şimdiki parola yeniden zorunlu
        await t.FormGonderAsync("/Account/Profil", "/Account/SifreDegistir",
            ("YeniParola", "BaskaParola99"), ("YeniParolaTekrar", "BaskaParola99"));
        Assert.True(GirisYapildi(await app.YeniTarayici().GirisAsync("admin", Parola)));
    }
}
