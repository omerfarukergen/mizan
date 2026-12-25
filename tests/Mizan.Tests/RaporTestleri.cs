using System.Net;
using Mizan.Models;

namespace Mizan.Tests;

public sealed class RaporTestleri : IDisposable
{
    private readonly MizanUygulamasi _app = new();
    public void Dispose() => _app.Dispose();

    [Fact]
    public async Task Ozet_yalniz_son_yedi_gunu_ve_kendi_kayitlarini_sayar()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        var (_, veli) = await _app.KullaniciAcAsync("veli");
        var bugun = DateTime.Today;
        _app.Db(d =>
        {
            Gorev Is(string ad, int? gun, bool bitti = false, int durum = 1, int? kisi = null) => new() { Baslik = ad, SonTarih = gun is { } g ? bugun.AddDays(g) : null, TamamlandiMi = bitti, Durum = durum, KullaniciId = kisi ?? id };
            d.Gorevler.AddRange(Is("Biten", -6, true), Is("Açık kalan", -2), Is("Bugünkü", 0, true),
                Is("Tarihsiz", null), Is("Eski", -7), Is("Yarınki", 1), Is("Silinmiş", -1, durum: 0), Is("Velinin işi", -1, kisi: veli));
            void Odak(int gun, int saat, int dk, int kisi) => d.OdakOturumlari.Add(new OdakOturumu { SureDakika = dk, BaslangicZamani = bugun.AddDays(gun).AddHours(saat), KullaniciId = kisi });
            Odak(0, 9, 50, id); Odak(-6, 0, 40, id); Odak(-7, 23, 30, id); Odak(-14, 9, 500, id); Odak(-1, 9, 900, veli);
            void Gider(int gun, decimal tutar, int kisi, string tur = "Gider", int durum = 1) => d.Harcamalar.Add(new Harcama { Baslik = "x", Tutar = tutar, Tarih = bugun.AddDays(gun), IslemTuru = tur, Durum = durum, KullaniciId = kisi });
            Gider(0, 100, id); Gider(-6, 150, id); Gider(-7, 400, id); Gider(-1, 7000, id, "Gelir"); Gider(-1, 60, id, durum: 0); Gider(-1, 900, veli);
            return d.SaveChanges();
        });

        var html = WebUtility.HtmlDecode(await t.MetinAsync("/Rapor"));
        Assert.All(new[] { "1 sa 30 dk", "Önceki 7 günden 1 sa fazla", "250 ₺", "150 ₺</span> az", "2/3", "Açık kalan" }, m => Assert.Contains(m, html));
        Assert.All(new[] { "Velinin", "Tarihsiz", "Eski", "Yarınki", "Silinmiş" }, m => Assert.DoesNotContain(m, html));
    }

    [Fact]
    public async Task Kayitsiz_hesapta_da_acilir()
    {
        var (t, _) = await _app.KullaniciAcAsync("ali");
        var html = WebUtility.HtmlDecode(await t.MetinAsync("/Rapor"));
        Assert.Contains("Bu yedi güne yazılmış iş yok.", html);
        Assert.DoesNotContain("Genelde", html);
    }
}
