using System.Net;
using System.Text.RegularExpressions;
using Mizan.Models;
using Mizan.Models.ViewModels;

namespace Mizan.Tests;

public sealed class GorevTestleri : IDisposable
{
    private readonly MizanUygulamasi _app = new();
    public void Dispose() => _app.Dispose();

    private static Gorev Is(string baslik, int? gun, int kisi = 0, string onem = "Orta", bool bitti = false, int? kategori = null) =>
        new() { Baslik = baslik, SonTarih = gun is { } n ? DateTime.Today.AddDays(n) : null, KullaniciId = kisi, Oncelik = onem, TamamlandiMi = bitti, KategoriId = kategori };

    private static string Isler(string html) =>
        Regex.Match(WebUtility.HtmlDecode(html).ReplaceLineEndings(" "), "<div class=\"iki\">.*?(?=<aside|<div class=\"dortlu\")").Value;

    [Fact]
    public void Isler_gunune_gore_ayrilir_bos_grup_donmez()
    {
        var bugun = DateTime.Today;
        var gruplar = GorevGrubu.Ayir([Is("a", -3), Is("b", 0), Is("c", 1), Is("d", 2), Is("e", 6), Is("f", 7), Is("g", null), Is("h", -9, bitti: true)], bugun);

        Assert.Equal(
            ["Gecikenler:a", "Bugün:b", "Yarın:c", "Bu hafta:d,e", "Daha sonra:f", "Tarihsiz:g", "Bitenler:h"],
            gruplar.Select(g => $"{g.Ad}:{string.Join(",", g.Isler.Select(i => i.Baslik))}"));
        Assert.Empty(GorevGrubu.Ayir([], bugun));
    }

    [Fact]
    public async Task Adim_eklenince_sayi_dogru_doner()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        var gorev = Is("Rapor", 0, id);
        _app.Db(d => { d.Gorevler.Add(gorev); return d.SaveChanges(); });
        var jeton = await t.JetonAsync("/Gorev");

        for (var i = 1; i <= 2; i++)
        {
            var yanit = await t.AjaxAsync("/Gorev/AltGorevEkle", jeton, new { gorevId = gorev.Id, baslik = "Adım" });
            Assert.Contains($"\"tamamlanan\":0,\"toplam\":{i}}}", await yanit.Content.ReadAsStringAsync());
        }
    }

    [Fact]
    public async Task Liste_acik_isleri_gosterir_bitenler_ayri_durur_arama_ikisini_de_bulur()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        var (_, baskasi) = await _app.KullaniciAcAsync("veli");
        var okul = _app.Db(d => d.Kategoriler.First(k => k.Tur == "Gorev" && k.KullaniciId == null).Id);
        _app.Db(d =>
        {
            d.Gorevler.AddRange(
                Is("Rapor yaz", -2, id, "Yuksek", kategori: okul), Is("Rapor oku", 3, id), Is("Rapor eski", -5, id, bitti: true),
                Is("Süt al", null, id, "Dusuk"), Is("Rapor gizli", 0, baskasi, "Yuksek", kategori: okul));
            return d.SaveChanges();
        });

        var hepsi = await t.MetinAsync("/Gorev");
        Assert.Matches("Gecikenler.*Rapor yaz.*2 gün gecikti.*Rapor oku.*Tarihsiz.*Süt al", Isler(hepsi));
        Assert.DoesNotContain("Rapor eski", hepsi);
        Assert.DoesNotContain("Rapor gizli", hepsi);
        Assert.Contains("3 açık iş, 1 tanesi gecikti", WebUtility.HtmlDecode(hepsi));

        var sayilar = Regex.Matches(WebUtility.HtmlDecode(hepsi), "class=\"m\">([^<]+)</span><span class=\"son sayi\">(\\d+)").Select(m => (m.Groups[1].Value, m.Groups[2].Value)).ToList();
        Assert.Contains(("Yapılacaklar", "3"), sayilar);
        Assert.Contains(("Önemliler", "1"), sayilar);
        Assert.Contains(("Bitenler", "1"), sayilar);
        // Sayılan her kategorinin açık işi vardır
        Assert.Equal(4, sayilar.Count);

        Assert.Matches("Rapor yaz.*Rapor oku.*Bitenler.*Rapor eski", Isler(await t.MetinAsync("/Gorev?arama=Rapor")));
        var biten = Isler(await t.MetinAsync("/Gorev?durumFiltre=tamamlanan"));
        Assert.Contains("Rapor eski", biten);
        Assert.DoesNotContain("Rapor oku", biten);
        Assert.DoesNotContain("gecikti", biten);
        var kategorili = Isler(await t.MetinAsync($"/Gorev?kategoriId={okul}"));
        Assert.Contains("Rapor yaz", kategorili);
        Assert.DoesNotContain("Rapor oku", kategorili);
    }

    [Theory]
    [InlineData("Yuksek", 0, "Hemen yap")]
    [InlineData("Yuksek", 2, "Hemen yap")]
    [InlineData("Yuksek", null, "Hemen yap")]
    [InlineData("Yuksek", 3, "Planla")]
    [InlineData("Orta", 0, "Hemen yap")]
    [InlineData("Orta", 1, "Planla")]
    [InlineData("Orta", null, "Planla")]
    [InlineData("Dusuk", -1, "Hızlıca hallet")]
    [InlineData("Dusuk", 2, "Hızlıca hallet")]
    [InlineData("Dusuk", 3, "Sonraya bırak")]
    [InlineData("Dusuk", null, "Sonraya bırak")]
    public async Task Onem_tablosu_isi_dogru_kutuya_koyar(string onem, int? gun, string kutu)
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        _app.Db(d => { d.Gorevler.Add(Is("Deneme işi", gun, id, onem)); return d.SaveChanges(); });

        var bolumler = Regex.Matches(WebUtility.HtmlDecode(await t.MetinAsync("/Gorev?gorunum=matris")), "<section>.*?</section>", RegexOptions.Singleline).Select(m => m.Value).ToList();

        Assert.Equal(4, bolumler.Count);
        Assert.Contains($"<h2>{kutu}</h2>", Assert.Single(bolumler, b => b.Contains("Deneme işi")));
    }

    [Fact]
    public async Task Listeden_hizli_ekleme_ve_formlar_kaydeder()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");

        await t.FormGonderAsync("/Gorev?oncelik=Yuksek", "/Gorev/Olustur", ("Baslik", "Fatura öde"), ("SonTarih", "2027-01-05"));
        var g = _app.Db(d => d.Gorevler.Single(x => x.KullaniciId == id));
        Assert.Equal(("Fatura öde", "Yuksek", new DateTime(2027, 1, 5), null), (g.Baslik, g.Oncelik, g.SonTarih, g.KategoriId));

        var duzenle = $"/Gorev/Duzenle/{g.Id}";
        var html = await t.MetinAsync(duzenle);
        Assert.Matches("value=\"Yuksek\"[^>]*checked|checked[^>]*value=\"Yuksek\"", html);
        await t.FormGonderAsync(duzenle, duzenle, ("Baslik", "Fatura öde"), ("Oncelik", "Dusuk"), ("SonTarih", ""), ("TamamlandiMi", "true"));
        g = _app.Db(d => d.Gorevler.Single(x => x.KullaniciId == id));
        Assert.Equal(("Dusuk", null, true), (g.Oncelik, g.SonTarih, g.TamamlandiMi));

        await t.FormGonderAsync(duzenle, $"/Gorev/Sil/{g.Id}");
        Assert.Equal(0, _app.Db(d => d.Gorevler.Single(x => x.KullaniciId == id).Durum));
    }
}
