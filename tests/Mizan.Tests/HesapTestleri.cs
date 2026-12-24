using System.Net;
using Mizan.Models;

namespace Mizan.Tests;

public sealed class HesapTestleri : IDisposable
{
    private readonly MizanUygulamasi _app = new();
    public void Dispose() => _app.Dispose();

    private (int Not, int Gorev, int Islem) SilinmisEkle(int kullaniciId, string ad) => _app.Db(d =>
    {
        var not = new NotKaydi { Baslik = ad + " not", KullaniciId = kullaniciId, Durum = 0 };
        var gorev = new Gorev { Baslik = ad + " görev", KullaniciId = kullaniciId, Durum = 0 };
        var islem = new Harcama { Baslik = ad + " kahve", Tutar = 95, IslemTuru = "Gider", KullaniciId = kullaniciId, KategoriId = d.Kategoriler.First(k => k.Tur == "Harcama").Id, Durum = 0 };
        d.AddRange(not, gorev, islem);
        d.SaveChanges();
        return (not.Id, gorev.Id, islem.Id);
    });

    [Fact]
    public async Task Cop_kutusu_yalniz_kendi_kayitlarini_gosterir_geri_yukler_ve_bosaltir()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        var (_, veli) = await _app.KullaniciAcAsync("veli");
        var benim = SilinmisEkle(id, "Alinin");
        var onun = SilinmisEkle(veli, "Velinin");

        var html = WebUtility.HtmlDecode(await t.MetinAsync("/CopKutusu"));
        Assert.Contains("Alinin not", html);
        Assert.Contains("Alinin görev", html);
        Assert.Contains("95 ₺", html);
        Assert.DoesNotContain("Velinin", html);

        await t.FormGonderAsync("/CopKutusu", "/CopKutusu/GeriYukle", ("tur", "not"), ("id", $"{benim.Not}"));
        await t.FormGonderAsync("/CopKutusu", "/CopKutusu/GeriYukle", ("tur", "gorev"), ("id", $"{onun.Gorev}"));
        await t.FormGonderAsync("/CopKutusu", "/CopKutusu/KaliciSil", ("tur", "finans"), ("id", $"{onun.Islem}"));
        await t.FormGonderAsync("/CopKutusu", "/CopKutusu/KaliciSil", ("tur", ""), ("id", $"{benim.Gorev}"));
        Assert.Equal(1, _app.Db(d => d.Notlar.Single(n => n.Id == benim.Not).Durum));
        Assert.Equal(0, _app.Db(d => d.Gorevler.Single(g => g.Id == onun.Gorev).Durum));
        Assert.True(_app.Db(d => d.Harcamalar.Any(h => h.Id == onun.Islem) && d.Gorevler.Any(g => g.Id == benim.Gorev)));

        await t.FormGonderAsync("/CopKutusu", "/CopKutusu/Bosalt");
        Assert.True(_app.Db(d => d.Notlar.Any(n => n.Id == benim.Not) && d.Notlar.Any(n => n.Id == onun.Not)));
        Assert.False(_app.Db(d => d.Gorevler.Any(g => g.Id == benim.Gorev) || d.Harcamalar.Any(h => h.Id == benim.Islem)));
    }

    [Fact]
    public async Task Yonetici_kullanicinin_kendi_kategorisini_goremez_degistiremez()
    {
        var (t, _) = await _app.KullaniciAcAsync("yonetici", rol: "Admin");
        var (_, veli) = await _app.KullaniciAcAsync("veli");
        var ozel = _app.Db(d =>
        {
            var k = new Kategori { KategoriAdi = "Veliye ozel", Tur = "Harcama", KullaniciId = veli, Durum = 1 };
            d.Add(k);
            d.SaveChanges();
            return k.Id;
        });

        Assert.DoesNotContain("Veliye ozel", await t.MetinAsync("/Kategori"));
        Assert.Equal(HttpStatusCode.NotFound, (await t.GetAsync($"/Kategori/Duzenle/{ozel}")).StatusCode);
        await t.AjaxAsync($"/Kategori/DurumGuncelle?id={ozel}", await t.JetonAsync("/Kategori"));
        Assert.Equal(1, _app.Db(d => d.Kategoriler.Single(k => k.Id == ozel).Durum));
    }

    [Fact]
    public async Task Kategori_formu_limiti_ve_simgeyi_kaydeder_limit_yalniz_giderde_kalir()
    {
        var (t, _) = await _app.KullaniciAcAsync("yonetici", rol: "Admin");
        await t.FormGonderAsync("/Kategori/Olustur?tur=Harcama", "/Kategori/Olustur",
            ("KategoriAdi", " Market "), ("Tur", "Harcama"), ("Renk", "#112233"), ("Ikon", "🛒"), ("AylikButceLimiti", "750.25"));
        var k = _app.Db(d => d.Kategoriler.Single(x => x.KategoriAdi == "Market"));
        Assert.Equal((750.25m, "🛒", 1), (k.AylikButceLimiti, k.Ikon, k.Durum));

        await t.FormGonderAsync($"/Kategori/Duzenle/{k.Id}", $"/Kategori/Duzenle/{k.Id}",
            ("KategoriAdi", "Market"), ("Tur", "Not"), ("Renk", "#112233"), ("Ikon", "🛒"), ("AylikButceLimiti", "750.25"), ("Durum", "0"));
        k = _app.Db(d => d.Kategoriler.Single(x => x.Id == k.Id));
        Assert.Equal((null, "Not", 0), (k.AylikButceLimiti, k.Tur, k.Durum));
    }

    [Fact]
    public async Task Izni_olmayan_403_gorur_giris_yapmayan_girise_gider()
    {
        var (t, _) = await _app.KullaniciAcAsync("ali");
        var yanit = await t.GetAsync("/Account/AccessDenied");
        Assert.Equal(HttpStatusCode.Forbidden, yanit.StatusCode);
        Assert.Contains("Bu sayfaya iznin yok", WebUtility.HtmlDecode(await yanit.Content.ReadAsStringAsync()));
        Assert.Equal(HttpStatusCode.Redirect, (await t.GetAsync("/Kategori")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await t.GetAsync("/Account/Kullanicilar")).StatusCode);

        foreach (var yol in new[] { "/Account/Profil", "/Account/TamYedekIndir", "/Account/Kullanicilar", "/CopKutusu" })
        {
            var anonim = await _app.YeniTarayici().GetAsync(yol);
            Assert.StartsWith("/Account/Login", anonim.Headers.Location?.PathAndQuery);
        }
    }

    [Fact]
    public async Task Hesap_formu_kapatilan_hatirlatmayi_ve_kurusu_kaydeder()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        await t.FormGonderAsync("/Account/Profil", "/Account/Profil",
            ("AdSoyad", "Ali Can"), ("ParaBirimi", "€"), ("AylikTasarrufHedefi", "1750.5"), ("EmailHatirlatmaAktif", "false"), ("TarayiciBildirimAktif", "true"));

        var k = _app.Db(d => d.Kullanicilar.Single(x => x.Id == id));
        Assert.Equal(("Ali Can", "€", 1750.5m), (k.AdSoyad, k.ParaBirimi, k.AylikTasarrufHedefi));
        Assert.False(k.EmailHatirlatmaAktif);
        Assert.True(k.TarayiciBildirimAktif);
    }
}
