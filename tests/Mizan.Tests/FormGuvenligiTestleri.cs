using System.Net;
using Mizan.Models;
using Mizan.Services;

namespace Mizan.Tests;

public sealed class FormGuvenligiTestleri : IDisposable
{
    private readonly MizanUygulamasi _app = new();
    public void Dispose() => _app.Dispose();

    [Theory]
    [InlineData("/Harcama/Olustur", "/Harcama/Olustur")]
    [InlineData("/Gorev/Olustur", "/Gorev/Olustur")]
    [InlineData("/Not/Olustur", "/Not/Olustur")]
    [InlineData("/Aliskanlik/Olustur", "/Aliskanlik/Olustur")]
    [InlineData("/Harcama?tab=tekrar", "/Harcama/TekrarEkle")]
    [InlineData("/Harcama?tab=butce", "/Harcama/HedefEkle")]
    public async Task Forma_eklenen_gizli_alanlarla_yeni_hesap_acilamaz(string sayfa, string aksiyon)
    {
        var (t, _) = await _app.KullaniciAcAsync("saldirgan");

        await t.FormGonderAsync(sayfa, aksiyon,
            ("Baslik", "x"), ("Ad", "x"), ("Tutar", "5"), ("HedefTutar", "5"), ("Tarih", "2026-12-23"),
            ("Kullanici.KullaniciAdi", "sizma"), ("Kullanici.Parola", "sizma-parola"), ("Kullanici.Rol", "Admin"));

        Assert.False(_app.Db(d => d.Kullanicilar.Any(k => k.KullaniciAdi == "sizma")));
    }

    [Fact]
    public async Task Kapak_yolu_formdan_verilip_site_disindaki_dosya_silinemez()
    {
        var (t, id) = await _app.KullaniciAcAsync("saldirgan");
        var dosya = Path.Combine(_app.KokKlasor, "onemli.txt");
        File.WriteAllText(dosya, "x");

        await t.FormGonderAsync("/Not/Olustur", "/Not/Olustur", ("Baslik", "not"), ("KapakResmiYolu", "../onemli.txt"));
        var not = _app.Db(d => d.Notlar.Single(n => n.KullaniciId == id));
        Assert.Null(not.KapakResmiYolu);

        // Eskiden kaydedilmiş zararlı bir yol olsa bile silme işlemi klasör dışına çıkmamalı
        _app.Db(d =>
        {
            var n = d.Notlar.Single(x => x.Id == not.Id);
            n.KapakResmiYolu = "../onemli.txt";
            n.Durum = 0;
            return d.SaveChanges();
        });
        await t.FormGonderAsync("/CopKutusu", "/CopKutusu/KaliciSil", ("tur", "not"), ("id", not.Id.ToString()));

        Assert.False(_app.Db(d => d.Notlar.Any(n => n.Id == not.Id)));
        Assert.True(File.Exists(dosya));
    }

    [Fact]
    public void Gorsel_silme_yalnizca_gorsel_klasorlerinde_calisir()
    {
        var gorsel = Path.Combine(_app.WebKoku, "NotImages", "a.png");
        var baska = Path.Combine(_app.WebKoku, "site.css");
        Directory.CreateDirectory(Path.GetDirectoryName(gorsel)!);
        File.WriteAllText(gorsel, "x");
        File.WriteAllText(baska, "x");

        foreach (var yol in new[] { "/site.css", "/NotImages/../site.css", baska, "", null })
            DosyaDogrulamaHelper.GuvenliGorselSil(_app.WebKoku, yol);
        Assert.True(File.Exists(baska));

        DosyaDogrulamaHelper.GuvenliGorselSil(_app.WebKoku, "/NotImages/a.png");
        Assert.False(File.Exists(gorsel));
    }

    [Fact]
    public async Task Baskasinin_notu_ve_kategorisi_goreve_baglanamaz()
    {
        var (_, kurbanId) = await _app.KullaniciAcAsync("kurban");
        var (t, id) = await _app.KullaniciAcAsync("saldirgan");
        var (notId, katId) = _app.Db(d =>
        {
            var n = new NotKaydi { Baslik = "GIZLI-NOT-BASLIGI", KullaniciId = kurbanId };
            var k = new Kategori { KategoriAdi = "GIZLI-KATEGORI", Tur = "Gorev", KullaniciId = kurbanId };
            d.AddRange(n, k);
            d.SaveChanges();
            return (n.Id, k.Id);
        });

        await t.FormGonderAsync("/Gorev/Olustur", "/Gorev/Olustur",
            ("Baslik", "g"), ("Oncelik", "Orta"), ("NotKaydiId", notId.ToString()), ("KategoriId", katId.ToString()));

        var gorev = _app.Db(d => d.Gorevler.Single(g => g.KullaniciId == id));
        Assert.Null(gorev.NotKaydiId);
        Assert.Null(gorev.KategoriId);
        Assert.DoesNotContain("GIZLI", await t.MetinAsync("/Gorev"));
    }

    [Fact]
    public async Task Normal_kayit_ve_duzenleme_calismaya_devam_eder()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        var katId = _app.Db(d => d.Kategoriler.First(k => k.Tur == "Gorev" && k.KullaniciId == null).Id);

        await t.FormGonderAsync("/Gorev/Olustur", "/Gorev/Olustur",
            ("Baslik", "ilk"), ("Aciklama", "detay"), ("Oncelik", "Yuksek"), ("SonTarih", "2026-12-30"), ("KategoriId", katId.ToString()));
        var g = _app.Db(d => d.Gorevler.Single(x => x.KullaniciId == id));
        Assert.Equal(("ilk", "detay", "Yuksek", new DateTime(2026, 12, 30), katId), (g.Baslik, g.Aciklama, g.Oncelik, g.SonTarih, g.KategoriId));

        await t.FormGonderAsync($"/Gorev/Duzenle/{g.Id}", $"/Gorev/Duzenle/{g.Id}",
            ("Id", g.Id.ToString()), ("Baslik", "yeni"), ("Oncelik", "Orta"), ("TamamlandiMi", "true"));
        g = _app.Db(d => d.Gorevler.Single(x => x.KullaniciId == id));
        Assert.Equal(("yeni", "Orta", true), (g.Baslik, g.Oncelik, g.TamamlandiMi));
    }

    [Fact]
    public async Task Csrf_jetonu_olmayan_istek_400_doner()
    {
        var (t, _) = await _app.KullaniciAcAsync("ali");
        Assert.Equal(HttpStatusCode.BadRequest, (await t.AjaxAsync("/Harcama/IslemKopyala?id=1")).StatusCode);
    }

    [Fact]
    public async Task Butun_ana_sayfalar_acilir()
    {
        var (t, _) = await _app.KullaniciAcAsync("ali");
        foreach (var yol in new[]
                 {
                     "/", "/Not", "/Not/Olustur", "/Gorev", "/Gorev?gorunum=matris", "/Gorev/Olustur", "/Harcama",
                     "/Harcama?tab=tekrar", "/Harcama?tab=butce", "/Harcama/Olustur", "/Harcama/CsvIndir", "/Aliskanlik",
                     "/Takvim", "/Takvim?gun=0001-01-01", "/Takvim?gun=9999-12-31", "/Takvim?gun=x", "/Rapor", "/Inbox", "/Radar", "/Radar/IlgiDallari", "/Radar/Bulten", "/CopKutusu",
                     "/Account/Profil", "/Account/TamYedekIndir"
                 })
        {
            var kod = (await t.GetAsync(yol)).StatusCode;
            Assert.True(kod == HttpStatusCode.OK, $"{yol} -> {(int)kod}");
        }
    }
}
