using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Mizan.Data;
using Mizan.Models;
using Mizan.Services;

namespace Mizan.Tests;

public sealed class RadarTestleri : IDisposable
{
    private readonly MizanUygulamasi _app = new();
    private readonly SahteEposta _eposta = new();
    public void Dispose() => _app.Dispose();

    private async Task<int> KullaniciVeHaberAsync(int haberSayisi)
    {
        var (_, id) = await _app.KullaniciAcAsync("ali");
        _app.Db(d =>
        {
            var k = d.Kullanicilar.Single(x => x.Id == id);
            k.Email = "ali@ornek.test";
            k.RadarKritikMailAktif = true;
            return d.SaveChanges();
        });
        HaberEkle(id, haberSayisi, 10);
        return id;
    }

    private void HaberEkle(int id, int adet, int puan) => _app.Db(d =>
    {
        for (var i = 0; i < adet; i++)
            d.RadarOgeleri.Add(new RadarOgesi
            {
                Baslik = $"haber {puan}-{i}", Link = "https://ornek.test/" + Guid.NewGuid(), LinkHash = Guid.NewGuid().ToString("N"),
                OnemPuani = puan, EklenmeTarihi = DateTime.Now, YayinTarihi = DateTime.Now, KullaniciId = id
            });
        return d.SaveChanges();
    });

    private async Task<T> CalistirAsync<T>(Func<RadarTaramaKoordinatorService, MizanDbContext, Task<T>> islem)
    {
        using var kapsam = _app.Services.CreateScope();
        var db = kapsam.ServiceProvider.GetRequiredService<MizanDbContext>();
        return await islem(new RadarTaramaKoordinatorService(db, null!, null!, _eposta,
            Options.Create(new RadarSettings()), NullLogger<RadarTaramaKoordinatorService>.Instance), db);
    }

    private Task<int> KritikIsleAsync(int id) => CalistirAsync(async (s, db) =>
        await s.KritikBildirimVeMailIsleAsync(await db.Kullanicilar.SingleAsync(k => k.Id == id), default));

    private int GonderildiSayisi(int id) => _app.Db(d => d.RadarOgeleri.Count(r => r.KullaniciId == id && r.MailGonderildiMi));
    private int BildirimSayisi(int id) => _app.Db(d => d.Bildirimler.Count(b => b.KullaniciId == id && b.Tur == "Radar"));

    /// <summary>Kayıtlı zamanları geriye alarak zamanın geçmesini taklit eder.</summary>
    private void ZamanGecir(int id, int dakika) => _app.Db(d =>
    {
        foreach (var r in d.RadarOgeleri.Where(r => r.KullaniciId == id)) r.EklenmeTarihi = r.EklenmeTarihi.AddMinutes(-dakika);
        foreach (var b in d.Bildirimler.Where(b => b.KullaniciId == id)) b.OlusturmaTarihi = b.OlusturmaTarihi.AddMinutes(-dakika);
        var k = d.Kullanicilar.Single(x => x.Id == id);
        k.SonKritikMailTarihi = k.SonKritikMailTarihi?.AddMinutes(-dakika);
        return d.SaveChanges();
    });

    [Fact]
    public async Task Gitmeyen_kritik_eposta_gonderildi_sayilmaz_ve_sonra_yeniden_denenir()
    {
        var id = await KullaniciVeHaberAsync(3);

        Assert.Equal(0, await KritikIsleAsync(id));
        Assert.Equal(0, GonderildiSayisi(id));

        // Bekleme süresi dolmadan servis yeniden zorlanmaz
        await KritikIsleAsync(id);
        Assert.Equal(1, _eposta.Deneme);

        ZamanGecir(id, 61);
        _eposta.Calisiyor = true;
        Assert.Equal(3, await KritikIsleAsync(id));
        Assert.Equal(3, GonderildiSayisi(id));

        ZamanGecir(id, 61);
        Assert.Equal(0, await KritikIsleAsync(id));
        Assert.Equal(2, _eposta.Deneme);
    }

    [Fact]
    public async Task Eposta_gitmese_de_ayni_haber_icin_tek_bildirim_olusur()
    {
        var id = await KullaniciVeHaberAsync(5);
        await KritikIsleAsync(id);
        ZamanGecir(id, 61);
        await KritikIsleAsync(id);
        Assert.Equal(1, BildirimSayisi(id));

        // Eskiler listede beklese bile, sonradan gelen daha düşük puanlı kritik haber bildirilir
        HaberEkle(id, 1, 9);
        await KritikIsleAsync(id);
        Assert.Equal(2, BildirimSayisi(id));
        Assert.Contains("haber 9-0", _app.Db(d => d.Bildirimler.Where(b => b.Tur == "Radar").OrderBy(b => b.Id).Last().Mesaj));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Bulten_yalnizca_gonderilirse_gonderildi_sayilir(bool calisiyor)
    {
        var id = await KullaniciVeHaberAsync(3);
        _eposta.Calisiyor = calisiyor;

        var sonuc = await CalistirAsync((s, _) => s.GunlukBultenGonderAsync(id, testModu: false, slotAdi: "Sabah"));

        Assert.Equal(calisiyor, sonuc.Basarili);
        Assert.Equal(calisiyor ? 3 : 0, GonderildiSayisi(id));
        var k = _app.Db(d => d.Kullanicilar.Single(x => x.Id == id));
        Assert.Equal(calisiyor, k.SonRadarBultenTarihi.HasValue);
        // Aynı bülten saati içinde her 15 dakikada bir yeniden denenmemeli
        Assert.EndsWith("_Sabah", k.SonRadarSlotAnahtari);
    }

    [Fact]
    public void Yakin_bulten_saatleri_birbirini_yeniden_tetiklemez()
    {
        var k = new Kullanici { RadarSabahSaat = "12:00", RadarOgleSaat = "13:00", RadarAksamSaat = "13:15" };
        var gonderilen = new List<string>();

        // Servis gibi 15 dakikada bir, iki gün boyunca
        for (var simdi = new DateTime(2026, 12, 24); simdi < new DateTime(2026, 12, 26); simdi = simdi.AddMinutes(15))
        {
            if (RadarTaramaKoordinatorService.SiradakiSlot(k, simdi) is not { } slot) continue;
            gonderilen.Add($"{simdi.Day}{slot}");
            k.SonRadarSlotAnahtari = RadarTaramaKoordinatorService.SlotIsaretle(k.SonRadarSlotAnahtari, simdi, slot);
            Assert.True(k.SonRadarSlotAnahtari.Length <= 40);
        }

        Assert.Equal(["24Sabah", "24Ogle", "24Aksam", "25Sabah", "25Ogle", "25Aksam"], gonderilen);
    }

    [Fact]
    public void Bultende_her_haber_bir_kez_gorunur_ve_metni_kacislidir()
    {
        var html = EpostaSablonu.Haberler("Sabah bülteni", "Günaydın <Ali>", [
            new() { Baslik = "Kur <b>arttı</b>", Ozet = "Kur <b>arttı</b> A Para", Kaynak = "A Para", Link = "https://ornek.com/?a=1&b=\"2\"", Kategori = "Finans", IlgiAlaniId = 3 },
            new() { Baslik = "Burs başvurusu", Kaynak = "https://www.ornek.com/", Link = "https://ornek.com/2", Kategori = "Egitim", SonTarihTahmini = DateTime.Today }
        ], "Not");

        Assert.Single(System.Text.RegularExpressions.Regex.Matches(html, "arttı"));
        Assert.DoesNotContain("<b>arttı", html);
        Assert.DoesNotContain("<Ali>", html);
        Assert.Contains("a=1&amp;b=&quot;2&quot;", html);
        Assert.Contains("Sertifika ve eğitim</h2>", html);
        Assert.Contains(">ornek.com", html);
        Assert.Contains("Son başvuru", html);
        Assert.DoesNotContain("border-top", html); // tek haberli kutuda ayraç olmaz
    }

    [Fact]
    public async Task Test_bulteni_gitmezse_basarisiz_doner()
    {
        var id = await KullaniciVeHaberAsync(3);
        var sonuc = await CalistirAsync((s, _) => s.GunlukBultenGonderAsync(id, testModu: true));
        Assert.False(sonuc.Basarili);
        Assert.Contains("gönderilemedi", sonuc.Mesaj);
    }

    [Theory]
    [InlineData("Faiz kararı belli oldu", "Faiz kararı belli oldu  A Para", "A Para", null)]
    [InlineData("KYK burs ücreti ne olacak?", "KYK burs ücreti ne olacak? https://www.ornek.com/", "https://www.ornek.com/", null)]
    [InlineData("KYK burs ücreti ne olacak?", "KYK burs ücreti ne olacak? https://www.ornek.com/", "ornek.com", null)]
    [InlineData("Uzun başlık burada kesiliyor…", "Uzun başlık burada kesiliyor - Örnek", "Örnek", null)]
    [InlineData("Faiz kararı", "  ", "A Para", null)]
    [InlineData("Faiz kararı", "Faiz kararı piyasaları etkiledi.", "A Para", "Faiz kararı piyasaları etkiledi.")]
    [InlineData("Faiz kararı", "Merkez Bankası oranı değiştirmedi.", null, "Merkez Bankası oranı değiştirmedi.")]
    public void Basligi_tekrarlayan_ozet_gizlenir(string baslik, string ozet, string? kaynak, string? beklenen) =>
        Assert.Equal(beklenen, RadarMetni.Ozet(baslik, ozet, kaynak));

    [Theory]
    [InlineData("https://www.ornek.com/", "ornek.com")]
    [InlineData("www.ornek.com.tr/haber?x=1", "ornek.com.tr")]
    [InlineData("DHA | Demirören Haber Ajansı", "DHA | Demirören Haber Ajansı")]
    [InlineData("", null)]
    public void Ham_adres_site_adina_doner(string kaynak, string? beklenen) => Assert.Equal(beklenen, RadarMetni.Kaynak(kaynak));

    [Fact]
    public async Task Listeler_sayilariyla_gelir_ve_yalniz_kendi_haberlerini_gosterir()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        var (_, veli) = await _app.KullaniciAcAsync("veli");
        HaberEkle(id, 2, 9);
        HaberEkle(id, 3, 4);
        HaberEkle(veli, 1, 7);
        _app.Db(d =>
        {
            var h = d.RadarOgeleri.First(r => r.KullaniciId == id && r.OnemPuani == 4);
            (h.OkunduMu, h.KaydedildiMi, h.Kategori) = (true, true, "Finans");
            return d.SaveChanges();
        });

        async Task<int> SayAsync(string yol) => System.Text.RegularExpressions.Regex.Count(await t.MetinAsync(yol), "data-haber=\"");
        Assert.Equal(5, await SayAsync("/Radar"));
        Assert.Equal(4, await SayAsync("/Radar?kategori=Okunmamis"));
        Assert.Equal(2, await SayAsync("/Radar?kategori=Onemli"));
        Assert.Equal(1, await SayAsync("/Radar?kategori=Kaydedilenler"));
        Assert.Equal(1, await SayAsync("/Radar?kategori=Finans"));
        Assert.Equal(2, await SayAsync("/Radar?ara=haber 9"));
        Assert.Equal(5, await SayAsync("/Radar?sayfa=99"));

        var html = await t.MetinAsync("/Radar?kategori=Finans");
        Assert.Contains("data-liste=\"Okunmamis\">4<", html);
        Assert.Contains("data-liste=\"Onemli\">2<", html);
        Assert.DoesNotContain("haber 7-", await t.MetinAsync("/Radar"));
    }

    [Fact]
    public async Task Bulten_ayarlari_kaydedilir_gecersiz_deger_kaydedilmez()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        Task<HttpResponseMessage> Gonder(string sabah, string esik) => t.FormGonderAsync("/Radar/Bulten", "/Radar/Bulten",
            ("RadarMailAktif", "true"), ("RadarSabahSaat", sabah), ("RadarOgleSaat", "12:15"), ("RadarAksamSaat", "20:00"),
            ("RadarSabahAktif", "true"), ("RadarKritikEsik", esik), ("KritikMailBeklemeDakika", "30"));

        await Gonder("07:45", "9");
        var k = _app.Db(d => d.Kullanicilar.Single(x => x.Id == id));
        Assert.Equal(("07:45", "07:45", "12:15", "20:00"), (k.RadarSabahSaat, k.RadarBultenSaati, k.RadarOgleSaat, k.RadarAksamSaat));
        Assert.Equal((true, true, false, false, 9, 30), (k.RadarMailAktif, k.RadarSabahAktif, k.RadarOgleAktif, k.RadarKritikMailAktif, k.RadarKritikEsik, k.KritikMailBeklemeDakika));

        await Gonder("25:99", "9");
        await Gonder("08:00", "11");
        Assert.Equal("07:45", _app.Db(d => d.Kullanicilar.Single(x => x.Id == id).RadarSabahSaat));
    }

    [Fact]
    public async Task Ilgi_dali_eklenir_kapanir_silinince_haberi_kalir()
    {
        var (t, id) = await _app.KullaniciAcAsync("ali");
        var (veli, _) = await _app.KullaniciAcAsync("veli");
        Assert.Contains("/Radar/IlgiAlaniToggle?id=", await t.MetinAsync("/Radar/IlgiDallari"));
        HaberEkle(id, 1, 5);
        var dal = _app.Db(d =>
        {
            var h = d.RadarOgeleri.Single(r => r.KullaniciId == id);
            h.IlgiAlaniId = d.IlgiAlanlari.First(i => i.KullaniciId == id).Id;
            d.SaveChanges();
            return h.IlgiAlaniId.Value;
        });

        await veli.AjaxAsync($"/Radar/IlgiAlaniSil?id={dal}", await veli.JetonAsync("/Radar"));
        await t.AjaxAsync($"/Radar/IlgiAlaniToggle?id={dal}", await t.JetonAsync("/Radar"));
        Assert.Equal(0, _app.Db(d => d.IlgiAlanlari.Single(i => i.Id == dal).Durum));

        await t.AjaxAsync($"/Radar/IlgiAlaniSil?id={dal}", await t.JetonAsync("/Radar"));
        Assert.False(_app.Db(d => d.IlgiAlanlari.Any(i => i.Id == dal)));
        Assert.Null(_app.Db(d => d.RadarOgeleri.Single(r => r.KullaniciId == id).IlgiAlaniId));
    }

    [Fact]
    public async Task Gelir_kategorisinin_turu_dogru_yazilir()
    {
        var (t, _) = await _app.KullaniciAcAsync("yonetici", rol: "Admin");
        var html = await t.MetinAsync("/Kategori");
        Assert.Matches("(?s)>Gelir</h2>(?:(?!</h2>).)*Burs", html);
    }
}
