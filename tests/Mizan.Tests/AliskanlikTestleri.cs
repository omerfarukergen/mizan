using System.Net;
using Mizan.Models;
using Mizan.Services;

namespace Mizan.Tests;

public sealed class AliskanlikTestleri : IDisposable
{
    private readonly MizanUygulamasi _app = new();
    public void Dispose() => _app.Dispose();

    private static HashSet<DateTime> Gunler(DateTime bugun, params int[] once) => once.Select(g => bugun.AddDays(-g)).ToHashSet();

    [Fact]
    public void Seri_bugun_isaretlenmediyse_dunden_sayilir()
    {
        var bugun = new DateTime(2026, 3, 1);
        Assert.Equal(3, SeriHelper.Guncel(Gunler(bugun, 0, 1, 2, 4), bugun));
        Assert.Equal(2, SeriHelper.Guncel(Gunler(bugun, 1, 2, 4), bugun));
        Assert.Equal(0, SeriHelper.Guncel(Gunler(bugun, 2, 3), bugun));
        Assert.Equal(4, SeriHelper.EnUzun(Gunler(bugun, 0, 1, 5, 6, 7, 8)));
        Assert.Equal(0, SeriHelper.EnUzun([]));
    }

    [Fact]
    public async Task Gun_isaretlenir_geri_alinir_gelecek_gun_ve_baskasininki_reddedilir()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        var (_, veli) = await _app.KullaniciAcAsync("veli");
        var (benim, onun) = _app.Db(d =>
        {
            var a = new Aliskanlik { Ad = "Kitap oku", KullaniciId = id };
            var b = new Aliskanlik { Ad = "Velinin koşusu", KullaniciId = veli };
            d.Aliskanliklar.AddRange(a, b);
            d.SaveChanges();
            return (a.Id, b.Id);
        });
        var jeton = await t.JetonAsync("/Aliskanlik");
        string Yol(int aliskanlik, int gun) => $"/Aliskanlik/GunToggle?id={aliskanlik}&tarih={DateTime.Today.AddDays(gun):yyyy-MM-dd}";
        int Sayi(int aliskanlik) => _app.Db(d => d.AliskanlikKayitlari.Count(k => k.AliskanlikId == aliskanlik && k.TamamlandiMi));

        await t.AjaxAsync(Yol(benim, -3), jeton);
        await t.AjaxAsync($"/Aliskanlik/GunToggle?id={benim}", jeton);
        Assert.Equal(2, Sayi(benim));
        await t.AjaxAsync(Yol(benim, -3), jeton);
        Assert.Equal(1, Sayi(benim));

        await t.AjaxAsync(Yol(benim, 1), jeton);
        await t.AjaxAsync(Yol(onun, 0), jeton);
        Assert.Equal(1, Sayi(benim));
        Assert.Equal(0, Sayi(onun));

        var html = WebUtility.HtmlDecode(await t.MetinAsync("/Aliskanlik"));
        Assert.Contains("1 gün üst üste, hedefine 20 gün var", html);
        Assert.DoesNotContain("Velinin", html);
    }

    [Fact]
    public async Task Duzenleme_eski_simgeyi_silmez_kaldirinca_listeden_cikar()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        var no = _app.Db(d =>
        {
            var a = new Aliskanlik { Ad = "Su iç", Ikon = "S", HedefGunSayisi = 30, KullaniciId = id };
            d.Aliskanliklar.Add(a);
            d.SaveChanges();
            return a.Id;
        });

        await t.FormGonderAsync($"/Aliskanlik/Duzenle/{no}", $"/Aliskanlik/Duzenle/{no}", ("Id", $"{no}"), ("Ad", " Bol su iç "), ("HedefGunSayisi", "40"));
        var kayit = _app.Db(d => d.Aliskanliklar.Single(a => a.Id == no));
        Assert.Equal(("Bol su iç", "S", 40), (kayit.Ad, kayit.Ikon, kayit.HedefGunSayisi));

        await t.FormGonderAsync($"/Aliskanlik/Duzenle/{no}", $"/Aliskanlik/Sil/{no}");
        Assert.Equal(0, _app.Db(d => d.Aliskanliklar.Single(a => a.Id == no).Durum));
        Assert.DoesNotContain("Bol su iç", WebUtility.HtmlDecode(await t.MetinAsync("/Aliskanlik")));
    }
}
