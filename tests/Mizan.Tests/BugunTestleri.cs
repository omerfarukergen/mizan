using System.Net;
using System.Text.RegularExpressions;
using Mizan.Models;
using Mizan.Models.ViewModels;
using Mizan.Services;

namespace Mizan.Tests;

public sealed class BugunTestleri : IDisposable
{
    private readonly MizanUygulamasi _app = new();
    public void Dispose() => _app.Dispose();

    private static DateTime G(string t) => DateTime.ParseExact(t, "yyyy-MM-dd", null);

    private static string Iso(int gun) => DateTime.Today.AddDays(gun).ToString("yyyy-MM-dd");

    private static string Gun(string html, int gun) =>
        Regex.Match(WebUtility.HtmlDecode(html), $"<section class=\"gun\" data-gun=\"{Iso(gun)}\".*?</section>", RegexOptions.Singleline).Value.ReplaceLineEndings(" ");

    [Fact]
    public async Task Bugun_geciken_ve_bugunku_isleri_gosterir_yarinki_kendi_gununde_durur()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        _app.Db(d =>
        {
            d.Gorevler.AddRange(
                new Gorev { Baslik = "Eskiden kalan", SonTarih = DateTime.Today.AddDays(-20), KullaniciId = id },
                new Gorev { Baslik = "Eskiden biten", SonTarih = DateTime.Today.AddDays(-20), TamamlandiMi = true, KullaniciId = id },
                new Gorev { Baslik = "Bugünkü", SonTarih = DateTime.Today, KullaniciId = id },
                new Gorev { Baslik = "Bugün biten", SonTarih = DateTime.Today, TamamlandiMi = true, KullaniciId = id },
                new Gorev { Baslik = "Yarınki", SonTarih = DateTime.Today.AddDays(1), KullaniciId = id });
            return d.SaveChanges();
        });

        var html = await t.MetinAsync("/Ajanda/Hafta");
        var bugun = Gun(html, 0);

        Assert.Matches("Gecikenler.*Eskiden kalan.*İşler.*1/2 bitti.*Bugünkü.*Bugün biten", bugun);
        Assert.Matches("is gecikti[^>]*>(?:(?!</li>).)*Eskiden kalan", bugun);
        Assert.DoesNotMatch("is gecikti[^>]*>(?:(?!</li>).)*Bugünkü", bugun);
        Assert.DoesNotContain("Eskiden biten", bugun);
        Assert.DoesNotContain("Yarınki", bugun);
        // Bugün pazar olsa da yarın ikinci haftada durur
        Assert.Contains("Yarınki", Gun(html, 1));
    }

    [Fact]
    public async Task Serit_pazartesiden_baslayan_on_dort_gundur_ve_gecmis_gunun_kaydini_da_gosterir()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        var pazartesi = -(((int)DateTime.Today.DayOfWeek + 6) % 7);
        _app.Db(d =>
        {
            d.Harcamalar.Add(new Harcama { Baslik = "Kahve", Tutar = 90, IslemTuru = "Gider", Tarih = DateTime.Today.AddDays(pazartesi), KullaniciId = id });
            return d.SaveChanges();
        });

        var html = await t.MetinAsync("/Ajanda/Hafta");
        var gunler = Regex.Matches(html, "data-gun-ac=\"([^\"]+)\"").Select(m => m.Groups[1].Value).ToList();

        Assert.Equal(Enumerable.Range(pazartesi, 14).Select(Iso), gunler);
        Assert.Matches("Kahve.*−90 ₺", Gun(html, pazartesi));
    }

    [Fact]
    public async Task Aliskanlik_halkasi_son_yedi_gunu_sayar()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        _app.Db(d =>
        {
            d.Aliskanliklar.Add(new Aliskanlik
            {
                Ad = "Kitap oku",
                KullaniciId = id,
                // Yedi gün öncesi pencerenin dışında, işareti kaldırılan gün de sayılmaz
                Kayitlar = [.. new[] { 0, 1, 6, 7 }.Select(g => new AliskanlikKayit { Tarih = DateTime.Today.AddDays(-g), TamamlandiMi = true }),
                    new AliskanlikKayit { Tarih = DateTime.Today.AddDays(-2), TamamlandiMi = false }]
            });
            return d.SaveChanges();
        });

        var bugun = Gun(await t.MetinAsync("/Ajanda/Hafta"), 0);
        Assert.Matches("3/7.*Kitap oku.*Bugün tamam", bugun);
    }

    [Fact]
    public async Task Gecikenleri_tasimak_yalniz_kendi_geciken_acik_islerini_yarina_alir()
    {
        var (_, veli) = await _app.KullaniciAcAsync("veli");
        var (ali, id) = await _app.KullaniciAcAsync("ali");
        var dun = DateTime.Today.AddDays(-1);
        _app.Db(d =>
        {
            d.Gorevler.AddRange(
                new Gorev { Baslik = "geciken", SonTarih = dun, KullaniciId = id },
                new Gorev { Baslik = "biten", SonTarih = dun, TamamlandiMi = true, KullaniciId = id },
                new Gorev { Baslik = "bugünkü", SonTarih = DateTime.Today, KullaniciId = id },
                new Gorev { Baslik = "velinin", SonTarih = dun, KullaniciId = veli });
            return d.SaveChanges();
        });

        (await ali.AjaxAsync("/Ajanda/GecikenleriTasi", await ali.JetonAsync("/Ajanda/Index"))).EnsureSuccessStatusCode();

        var tarihler = _app.Db(d => d.Gorevler.ToDictionary(g => g.Baslik, g => g.SonTarih));
        Assert.Equal(DateTime.Today.AddDays(1), tarihler["geciken"]);
        Assert.Equal((dun, DateTime.Today, dun), (tarihler["biten"], tarihler["bugünkü"], tarihler["velinin"]));
    }

    [Fact]
    public async Task Menu_sayilari_acik_isleri_sayar()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        Assert.Contains("\"bugun\":0,\"gorev\":0", await t.MetinAsync("/Ajanda/MenuSayilari"));

        _app.Db(d =>
        {
            d.Gorevler.AddRange(
                new Gorev { Baslik = "a", SonTarih = DateTime.Today.AddDays(-3), KullaniciId = id },
                new Gorev { Baslik = "b", SonTarih = DateTime.Today, KullaniciId = id },
                new Gorev { Baslik = "c", SonTarih = DateTime.Today.AddDays(4), KullaniciId = id },
                new Gorev { Baslik = "d", KullaniciId = id },
                new Gorev { Baslik = "e", SonTarih = DateTime.Today, TamamlandiMi = true, KullaniciId = id });
            return d.SaveChanges();
        });

        Assert.Contains("\"bugun\":2,\"gorev\":4", await t.MetinAsync("/Ajanda/MenuSayilari"));
    }

    [Fact]
    public async Task Hafta_baskasinin_kaydini_gostermez()
    {
        var (_, veli) = await _app.KullaniciAcAsync("veli");
        var (ali, _) = await _app.KullaniciAcAsync("ali");
        _app.Db(d =>
        {
            d.Gorevler.Add(new Gorev { Baslik = "Velinin işi", SonTarih = DateTime.Today, KullaniciId = veli });
            d.OnemliGunler.Add(new OnemliGun { Baslik = "Velinin günü", HedefTarih = DateTime.Today.AddDays(2), KullaniciId = veli });
            d.Harcamalar.Add(new Harcama { Baslik = "Velinin gideri", Tutar = 10, IslemTuru = "Gider", Tarih = DateTime.Today, KullaniciId = veli });
            d.TekrarEdenIslemler.Add(new TekrarEdenIslem { Baslik = "Velinin kirası", Tutar = 10, IslemTuru = "Gider", Periyot = "Haftalik", SonIslenmeTarihi = DateTime.Today, KullaniciId = veli });
            return d.SaveChanges();
        });

        Assert.DoesNotContain("Velinin", WebUtility.HtmlDecode(await ali.MetinAsync("/Ajanda/Hafta")));
    }

    [Fact]
    public async Task Acilmak_istenen_gun_seridin_disindaysa_bugun_acilir()
    {
        var (t, _) = await _app.KullaniciAcAsync("ali");
        async Task<string> AcikAsync(int gun) =>
            Regex.Match(await t.MetinAsync("/Ajanda/Hafta?acik=" + Iso(gun)), "<section class=\"gun\" data-gun=\"([^\"]+)\"(?![^>]*hidden)[^>]*>").Groups[1].Value;

        Assert.Equal(Iso(3), await AcikAsync(3));
        Assert.Equal(Iso(0), await AcikAsync(40));
    }

    [Fact]
    public async Task Takvim_haftalik_odemeyi_de_gosterir_islenmis_vadeyi_ikinci_kez_saymaz()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        _app.Db(d =>
        {
            d.TekrarEdenIslemler.Add(new TekrarEdenIslem { Baslik = "Haftalık kurs", Tutar = 100, IslemTuru = "Gider", Periyot = "Haftalik", SonIslenmeTarihi = DateTime.Today, KullaniciId = id });
            return d.SaveChanges();
        });

        Assert.DoesNotContain("Haftalık kurs", GunPaneli(await t.MetinAsync("/Takvim")));
        Assert.Contains("Haftalık kurs", GunPaneli(await t.MetinAsync("/Takvim?gun=" + Iso(7))));
    }

    private static string GunPaneli(string html) =>
        WebUtility.HtmlDecode(Regex.Match(html, "<section[^>]*data-parca=\"gun\".*?</section>", RegexOptions.Singleline).Value);

    [Fact]
    public async Task Takvim_secilen_gunun_kendi_kayitlarini_gosterir()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        var (_, veli) = await _app.KullaniciAcAsync("veli");
        var gun = new DateTime(2025, 3, 14);
        _app.Db(d =>
        {
            foreach (var (kisi, ad) in new[] { (id, "Alinin"), (veli, "Velinin") })
            {
                d.Gorevler.Add(new Gorev { Baslik = ad + " işi", SonTarih = gun.AddHours(15), KullaniciId = kisi });
                d.Notlar.Add(new NotKaydi { Baslik = ad + " notu", GuncellemeTarihi = gun.AddHours(9), KullaniciId = kisi });
                d.Harcamalar.Add(new Harcama { Baslik = ad + " kahvesi", Tutar = 90, Tarih = gun, IslemTuru = "Gider", KullaniciId = kisi });
                d.OdakOturumlari.Add(new OdakOturumu { SureDakika = 25, BaslangicZamani = gun.AddHours(10), KullaniciId = kisi });
            }
            return d.SaveChanges();
        });

        var html = await t.MetinAsync("/Takvim?gun=2025-03-14");
        Assert.Contains("<h1>Mart</h1>", html);
        var panel = GunPaneli(html);
        Assert.All(new[] { "14 Mart Cuma", "Alinin işi", "Alinin notu", "Alinin kahvesi", "25 dk" }, m => Assert.Contains(m, panel));
        Assert.DoesNotContain("Velinin", WebUtility.HtmlDecode(html));
        Assert.DoesNotContain("Alinin", GunPaneli(await t.MetinAsync("/Takvim?gun=2025-03-15")));
        Assert.Contains($"<h1>{DateTime.Today.ToString("MMMM", BicimHelper.Tr)}</h1>", WebUtility.HtmlDecode(await t.MetinAsync("/Takvim?gun=9999-12-31")));
    }

    [Fact]
    public async Task Arama_bos_sorguda_kullanicinin_linklerini_getirir()
    {
        var (_, veli) = await _app.KullaniciAcAsync("veli");
        var (ali, id) = await _app.KullaniciAcAsync("ali");
        _app.Db(d =>
        {
            d.YerImleri.AddRange(
                new YerImi { Baslik = "Alinin linki", Url = "https://ornek.test/a", KullaniciId = id },
                new YerImi { Baslik = "Velinin linki", Url = "https://ornek.test/v", KullaniciId = veli });
            return d.SaveChanges();
        });

        var json = Regex.Unescape(await ali.MetinAsync("/Ajanda/HizliAra?q="));
        Assert.Contains("Alinin linki", json);
        Assert.DoesNotContain("Velinin linki", json);
    }

    // ---- Günlük pay ----

    private static TekrarEdenIslem Kural(string baslik, string tur, decimal tutar, int gun, string son) =>
        new() { Baslik = baslik, IslemTuru = tur, Tutar = tutar, Periyot = "Aylik", IslemGunu = gun, SonIslenmeTarihi = G(son) };

    [Fact]
    public void Gunluk_pay_gelir_gunune_kadarki_odemeleri_duser_ve_asagi_yuvarlar()
    {
        var pay = HaftaService.PayHesapla(
            [Kural("Burs", "Gelir", 4500, 6, "2026-12-06"), Kural("Abonelik", "Gider", 240, 25, "2026-11-25"), Kural("Kira", "Gider", 2800, 23, "2026-12-23")],
            [new(G("2026-12-06"), 7700m), new(G("2026-12-23"), -4075.50m)],
            G("2027-01-06"), G("2027-01-06"), G("2026-12-24"));

        Assert.Equal((13, 3624.50m, 240m, 260m), (pay.GunSayisi, pay.Eldeki, pay.BeklenenOdemeler, pay.Gunluk));
    }

    [Fact]
    public void Gunluk_pay_ileri_tarihli_gideri_beklenen_sayar_ileri_tarihli_geliri_saymaz()
    {
        var pay = HaftaService.PayHesapla([], [new(G("2026-12-01"), 1000m), new(G("2026-12-28"), -300m), new(G("2026-12-29"), 5000m)],
            null, G("2027-01-01"), G("2026-12-24"));

        Assert.Equal((8, 1000m, 300m, 87m), (pay.GunSayisi, pay.Eldeki, pay.BeklenenOdemeler, pay.Gunluk));
        Assert.Null(pay.GelirTarihi);
    }

    [Fact]
    public void Harcama_dagilimi_dort_kategoriyi_ayirir_kalanini_digerde_toplar()
    {
        HaftaService.Hareket H(decimal tutar, string? kategori, string gun = "2026-12-10") => new(G(gun), tutar, kategori);
        var pay = HaftaService.PayHesapla([],
            [H(5000, "Burs"), H(-10, "Spor"), H(-400, "Kira"), H(-300, "Ulaşım"), H(-200, "Eğitim"), H(-50, "Ulaşım"), H(-100, "Yemek"), H(-5, null), H(-900, "Tatil", "2026-12-30")],
            null, G("2027-01-01"), G("2026-12-24"));

        Assert.Equal<KategoriPayi>([new("Kira", 400), new("Ulaşım", 350), new("Eğitim", 200), new("Yemek", 100), new("Diğer", 15)], pay.Dagilim);
        // Dağılım ile eldeki, dönemin gelirini verir
        Assert.Equal(5000m, pay.Dagilim.Sum(p => p.Tutar) + pay.Eldeki);
    }

    [Fact]
    public void Gunluk_pay_odemeler_eldekini_asarsa_eksiye_duser()
    {
        var pay = HaftaService.PayHesapla([Kural("Kira", "Gider", 2800, 28, "2026-11-28")], [new(G("2026-12-01"), 1000m)],
            null, G("2027-01-01"), G("2026-12-24"));

        Assert.Equal(-1800m, pay.Kalan);
    }

    [Fact]
    public void Sonraki_gelir_en_yakin_vadeli_olandir()
    {
        var sonuc = HaftaService.SonrakiGelir(
            [Kural("Maaş", "Gelir", 9000, 15, "2026-12-15"), Kural("Burs", "Gelir", 4500, 6, "2026-12-06"), Kural("Kira", "Gider", 1, 25, "2026-11-25")],
            G("2026-12-24"));

        Assert.Equal(("Burs", G("2027-01-06")), (sonuc!.Value.Kural.Baslik, sonuc.Value.Vade));
        Assert.Null(HaftaService.SonrakiGelir([], G("2026-12-24")));
    }
}
