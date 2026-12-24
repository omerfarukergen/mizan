using System.Net;
using Mizan.Models;
using Mizan.Services;

namespace Mizan.Tests;

public sealed class NotTestleri : IDisposable
{
    private readonly MizanUygulamasi _app = new();
    public void Dispose() => _app.Dispose();

    private int NotEkle(int kullaniciId, string baslik, string? icerik = null, int gun = 0, bool sabit = false, int? kategoriId = null)
    {
        var not = new NotKaydi
        {
            Baslik = baslik, Icerik = icerik, SabitlendiMi = sabit, KategoriId = kategoriId, KullaniciId = kullaniciId,
            GuncellemeTarihi = DateTime.Today.AddDays(-gun).AddHours(9)
        };
        _app.Db(d => { d.Notlar.Add(not); return d.SaveChanges(); });
        return not.Id;
    }

    [Theory]
    [InlineData("## Alınacaklar\n- [ ] **Süt**\n- [x] Ekmek\n", "Alınacaklar, Süt, Ekmek")]
    [InlineData("| a | b |\n|---|---|\nBak: [site](https://a.test)", "| a | b | Bak: site")]
    [InlineData("```js\nkod()\n```\nson_satir_2 kalır", "kod(), son_satir_2 kalır")]
    [InlineData(null, "")]
    public void Ozet_bicim_isaretlerini_gostermez(string? icerik, string beklenen) => Assert.Equal(beklenen, BicimHelper.NotOzeti(icerik));

    [Fact]
    public async Task Liste_gunlere_ayrilir_yalniz_kendi_notlarini_gosterir()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        var (_, veli) = await _app.KullaniciAcAsync("veli");
        NotEkle(id, "Raptiyeli", sabit: true, gun: 90);
        NotEkle(id, "Taze", "- <b>madde</b>");
        NotEkle(id, "Dünkü", gun: 1, kategoriId: 1);
        NotEkle(veli, "Velinin notu");

        var ham = await t.MetinAsync("/Not");
        Assert.DoesNotContain("<b>madde</b>", ham);
        var html = WebUtility.HtmlDecode(ham);
        var sira = new[] { "Sabitlenenler</h2>", "Raptiyeli", "Bugün</h2>", "Taze", "Dün</h2>", "Dünkü" }.Select(s => html.IndexOf(s, StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, sira);
        Assert.Equal(sira.Order(), sira);
        Assert.DoesNotContain("Velinin", html);
        Assert.DoesNotContain("Taze", await t.MetinAsync("/Not?kategoriId=1"));
        Assert.DoesNotContain("Taze", await t.MetinAsync("/Not?sadeceSabit=true"));
        Assert.Contains("Dünkü", WebUtility.HtmlDecode(await t.MetinAsync("/Not?arama=nkü")));
    }

    [Fact]
    public async Task Sabitlemek_notun_tarihini_degistirmez()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        var not = NotEkle(id, "Eski", gun: 40);
        var once = _app.Db(d => d.Notlar.Single(n => n.Id == not).GuncellemeTarihi);

        await t.AjaxAsync($"/Not/SabitleDegistir?id={not}", await t.JetonAsync("/Not"));

        var sonra = _app.Db(d => d.Notlar.Single(n => n.Id == not));
        Assert.True(sonra.SabitlendiMi);
        Assert.Equal(once, sonra.GuncellemeTarihi);
    }

    [Fact]
    public async Task Form_basligi_tek_satira_indirir_ve_baskasinin_notunu_acmaz()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        var (veli, _) = await _app.KullaniciAcAsync("veli");
        await t.FormGonderAsync("/Not/Olustur", "/Not/Olustur", ("Baslik", "Uzun\r\nbaşlık "), ("Icerik", "a\nb"), ("SabitlendiMi", "true"));
        var not = _app.Db(d => d.Notlar.Single(n => n.KullaniciId == id));

        Assert.Equal(("Uzun başlık", true), (not.Baslik, not.SabitlendiMi));
        Assert.Contains("Uzun başlık", WebUtility.HtmlDecode(await t.MetinAsync($"/Not/Duzenle/{not.Id}")));
        Assert.Equal(HttpStatusCode.NotFound, (await veli.GetAsync($"/Not/Duzenle/{not.Id}")).StatusCode);
    }
}
