using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Mizan.Data;
using Mizan.Models;
using Mizan.Services;

namespace Mizan.Tests;

public sealed class HatirlatmaTestleri : IDisposable
{
    private static readonly DateTime Zaman = new(2026, 12, 23, 23, 50, 0);

    private readonly MizanUygulamasi _app = new();
    private readonly SahteEposta _eposta = new();
    private readonly HatirlatmaBackgroundService _servis = new(null!, NullLogger<HatirlatmaBackgroundService>.Instance);
    public void Dispose() => _app.Dispose();

    private async Task<int> GorevAcAsync()
    {
        var (_, id) = await _app.KullaniciAcAsync("ali");
        return _app.Db(d =>
        {
            var k = d.Kullanicilar.Single(x => x.Id == id);
            k.Email = "ali@ornek.test";
            k.EmailHatirlatmaAktif = true;
            var g = new Gorev { Baslik = "Faturayı öde", HatirlatmaZamani = Zaman, KullaniciId = id };
            d.Gorevler.Add(g);
            d.SaveChanges();
            return g.Id;
        });
    }

    /// <summary>Servisin gerçekte yaptığı gibi verilen aralıkta dakikada bir çalıştırır.</summary>
    private async Task DakikaDakikaAsync(DateTime baslangic, int dakika)
    {
        for (var i = 0; i < dakika; i++)
        {
            using var kapsam = _app.Services.CreateScope();
            await _servis.GorevHatirlatmalariniIsleAsync(
                kapsam.ServiceProvider.GetRequiredService<MizanDbContext>(), _eposta, baslangic.AddMinutes(i), default);
        }
    }

    private bool Gonderildi(int id) => _app.Db(d => d.Gorevler.Single(g => g.Id == id).MailGonderildiMi);
    private int BildirimSayisi() => _app.Db(d => d.Bildirimler.Count(b => b.Tur == "Hatirlatma"));

    [Fact]
    public async Task Gitmeyen_hatirlatma_yarim_saatte_bir_denenir_ve_duzelince_gider()
    {
        var id = await GorevAcAsync();

        await DakikaDakikaAsync(Zaman, 61);
        Assert.Equal(3, _eposta.Deneme);
        Assert.False(Gonderildi(id));
        // Gece yarısı geçilse bile aynı hatırlatma için tek bildirim
        Assert.Equal(1, BildirimSayisi());

        _eposta.Calisiyor = true;
        await DakikaDakikaAsync(Zaman.AddMinutes(61), 60);
        Assert.Equal(4, _eposta.Deneme);
        Assert.True(Gonderildi(id));
        Assert.Equal(1, BildirimSayisi());
    }

    [Fact]
    public async Task Bir_gun_sonra_birakilir_ama_gonderildi_diye_isaretlenmez()
    {
        var id = await GorevAcAsync();
        await DakikaDakikaAsync(Zaman, 1);
        await DakikaDakikaAsync(Zaman.AddHours(24).AddMinutes(1), 90);

        Assert.Equal(1, _eposta.Deneme);
        Assert.False(Gonderildi(id));

        // Hatırlatma ertelenirse yeni zamanında yeniden denenir
        _app.Db(d => { d.Gorevler.Single(g => g.Id == id).HatirlatmaZamani = Zaman.AddDays(2); return d.SaveChanges(); });
        _eposta.Calisiyor = true;
        await DakikaDakikaAsync(Zaman.AddDays(2), 1);
        Assert.True(Gonderildi(id));
        Assert.Equal(2, BildirimSayisi());
    }

    [Fact]
    public async Task Eposta_ayari_yoksa_yalniz_bildirim_olusur()
    {
        var id = await GorevAcAsync();
        var ayarsiz = new SahteEposta { AyarliMi = false };
        using var kapsam = _app.Services.CreateScope();
        await _servis.GorevHatirlatmalariniIsleAsync(kapsam.ServiceProvider.GetRequiredService<MizanDbContext>(), ayarsiz, Zaman, default);

        Assert.Equal((0, 1), (ayarsiz.Deneme, BildirimSayisi()));
        Assert.True(Gonderildi(id));
    }

    [Fact]
    public async Task Uygulama_kapaliyken_gecen_hatirlatma_acilinca_yine_gider()
    {
        var id = await GorevAcAsync();
        _eposta.Calisiyor = true;
        await DakikaDakikaAsync(Zaman.AddDays(3), 5);
        Assert.Equal(1, _eposta.Deneme);
        Assert.True(Gonderildi(id));
    }
}
