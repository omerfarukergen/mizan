using Microsoft.Extensions.Logging.Abstractions;
using Mizan.Models;
using Mizan.Services;

namespace Mizan.Tests;

/// <summary>Tekrar kurallarını sabit tarihlerle, günü gününe ilerleterek dener.</summary>
public class TekrarTakvimiTestleri
{
    private static DateTime G(string t) => DateTime.ParseExact(t, "yyyy-MM-dd", null);

    /// <summary>Servisin her gün çalıştığını varsayıp işlenen vade tarihlerini toplar.</summary>
    private static string[] Isle(string periyot, int gun, DateTime? son, string baslangic, string bitis)
    {
        var kural = new TekrarEdenIslem { Periyot = periyot, IslemGunu = gun, SonIslenmeTarihi = son };
        var sonuc = new List<string>();
        for (var bugun = G(baslangic); bugun <= G(bitis); bugun = bugun.AddDays(1))
        {
            if (TekrarEdenIslemService.VadesiGelenTarih(kural, bugun) is not { } vade) continue;
            sonuc.Add(vade.ToString("yyyy-MM-dd"));
            kural.SonIslenmeTarihi = periyot == "Yillik" ? vade : bugun;
        }
        return [.. sonuc];
    }

    [Fact]
    public void Yillik_odeme_her_yil_ayni_gun_bir_kez_islenir() =>
        Assert.Equal(["2027-12-20", "2028-12-20"], Isle("Yillik", 20, G("2026-12-20"), "2026-12-21", "2029-12-19"));

    [Fact]
    public void Yillik_29_subat_artik_olmayan_yilda_28_subatta_islenir() =>
        Assert.Equal(["2029-02-28", "2030-02-28", "2031-02-28", "2032-02-29"], Isle("Yillik", 29, G("2028-02-29"), "2028-03-01", "2032-12-31"));

    [Fact]
    public void Yillik_odeme_uygulama_kapaliyken_kacarsa_vade_ayi_kaymaz() =>
        Assert.Equal(["2027-12-28", "2028-12-28"], Isle("Yillik", 28, G("2026-12-28"), "2028-01-05", "2029-06-01"));

    [Fact]
    public void Aylik_31_kisa_aylarda_son_gunde_islenir() =>
        Assert.Equal(["2027-01-31", "2027-02-28", "2027-03-31", "2027-04-30"], Isle("Aylik", 31, G("2026-12-31"), "2027-01-01", "2027-04-30"));

    [Fact]
    public void Haftalik_yedi_gunde_bir_islenir() =>
        Assert.Equal(["2026-12-30", "2027-01-06"], Isle("Haftalik", 1, G("2026-12-23"), "2026-12-24", "2027-01-10"));

    [Theory]
    // periyot, gün, form tarihi, bu dönemi işle?, ilk otomatik işlenmesi beklenen tarih (kural 23.12.2026'da oluşturuluyor)
    [InlineData("Aylik", 5, "2026-12-23", false, "2027-01-05")]
    [InlineData("Aylik", 28, "2026-12-23", false, "2026-12-28")]
    [InlineData("Aylik", 5, "2026-12-05", true, "2027-01-05")]
    [InlineData("Haftalik", 1, "2026-12-23", false, "2026-12-30")]
    [InlineData("Yillik", 5, "2026-12-05", false, "2027-12-05")]
    [InlineData("Yillik", 28, "2026-12-28", false, "2026-12-28")]
    [InlineData("Yillik", 15, "2026-11-15", true, "2027-11-15")]
    [InlineData("Yillik", 10, "2027-03-10", false, "2027-03-10")]
    [InlineData("Yillik", 10, "2027-03-10", true, "2028-03-10")]
    [InlineData("Yillik", 28, "2026-12-23", true, "2027-12-28")]
    public void Yeni_kuralin_ilk_islenme_tarihi(string periyot, int gun, string tarih, bool buDonemIsle, string beklenen)
    {
        var bugun = G("2026-12-23");
        var son = TekrarEdenIslemService.IlkIslenmeTarihi(periyot, gun, G(tarih), buDonemIsle, bugun);

        Assert.Equal(beklenen, Isle(periyot, gun, son, "2026-12-23", "2028-12-31")[0]);

        // Ekranda gösterilen "sonraki tarih" de gerçekte işlenecek tarihle aynı olmalı
        var servis = new TekrarEdenIslemService(null!, NullLogger<TekrarEdenIslemService>.Instance);
        var kural = new TekrarEdenIslem { Periyot = periyot, IslemGunu = gun, SonIslenmeTarihi = son };
        Assert.Equal(beklenen, servis.SonrakiTarihiHesapla(kural, bugun).ToString("yyyy-MM-dd"));
    }
}
