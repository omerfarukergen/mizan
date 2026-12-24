using System.Net;
using System.Text.RegularExpressions;
using Mizan.Models;

namespace Mizan.Tests;

public sealed class BugunTestleri : IDisposable
{
    private readonly MizanUygulamasi _app = new();
    public void Dispose() => _app.Dispose();

    [Fact]
    public async Task Gunu_kapat_yalniz_bugune_kadar_olan_gorevleri_bitmemis_sayar()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        _app.Db(d =>
        {
            d.Gorevler.AddRange(
                new Gorev { Baslik = "Dünden kalan", SonTarih = DateTime.Today.AddDays(-1), KullaniciId = id },
                new Gorev { Baslik = "Bugünkü", SonTarih = DateTime.Today, KullaniciId = id },
                new Gorev { Baslik = "Yarınki", SonTarih = DateTime.Today.AddDays(1), KullaniciId = id });
            return d.SaveChanges();
        });

        var html = WebUtility.HtmlDecode(await t.MetinAsync("/Ajanda/Index"));
        var pencere = Regex.Match(html, "id=\"gunuKapatModal\".*?</form>", RegexOptions.Singleline).Value;

        Assert.Contains("Dünden kalan", pencere);
        Assert.Contains("Bugünkü", pencere);
        Assert.DoesNotContain("Yarınki", pencere);
    }
}
