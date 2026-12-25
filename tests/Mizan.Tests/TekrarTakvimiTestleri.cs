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
            var vadeler = TekrarEdenIslemService.VadesiGelenTarihler(kural, bugun);
            if (vadeler.Count == 0) continue;
            sonuc.AddRange(vadeler.Select(v => v.ToString("yyyy-MM-dd")));
            kural.SonIslenmeTarihi = vadeler[^1];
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
    // Uygulama bu tarihte ilk kez açılıyor; kaçan dönemlerin hepsi kendi vadesiyle yazılmalı
    [InlineData("Aylik", 25, "2026-11-25", "2027-01-02", "2026-12-25")]
    [InlineData("Aylik", 25, "2026-11-25", "2027-01-24", "2026-12-25")]
    [InlineData("Aylik", 25, "2026-12-25", "2027-03-26", "2027-01-25 2027-02-25 2027-03-25")]
    [InlineData("Aylik", 31, "2026-12-31", "2027-03-01", "2027-01-31 2027-02-28")]
    [InlineData("Haftalik", 1, "2026-12-01", "2026-12-24", "2026-12-08 2026-12-15 2026-12-22")]
    [InlineData("Yillik", 10, "2024-03-10", "2026-12-24", "2025-03-10 2026-03-10")]
    public void Kacan_donemler_sonradan_islenir(string periyot, int gun, string son, string acilis, string beklenen) =>
        Assert.Equal(beklenen.Split(' '), Isle(periyot, gun, G(son), acilis, acilis));

    [Theory]
    [InlineData("Aylik", 25, "2026-11-25", "2026-12-25 2027-01-25")]
    [InlineData("Aylik", 23, "2026-12-23", "2027-01-23")]
    [InlineData("Aylik", 31, "2026-11-30", "2026-12-31 2027-01-31")]
    [InlineData("Haftalik", 1, "2027-01-10", "2027-01-17 2027-01-24 2027-01-31")]
    [InlineData("Yillik", 10, "2026-01-10", "2027-01-10")]
    [InlineData("Yillik", 10, "2026-03-10", "")]
    public void Gelecek_vadeler_yalniz_istenen_araligi_verir(string periyot, int gun, string son, string beklenen) =>
        Assert.Equal(beklenen, string.Join(' ', TekrarEdenIslemService.GelecekVadeler(
            new TekrarEdenIslem { Periyot = periyot, IslemGunu = gun, SonIslenmeTarihi = G(son) }, G("2026-12-24"), G("2027-01-31")).Select(v => v.ToString("yyyy-MM-dd"))));

    [Theory]
    [InlineData("Aylik", 31, "2027-03-31", "2027-02-28")]
    [InlineData("Haftalik", 1, "2027-01-06", "2026-12-30")]
    [InlineData("Yillik", 6, "2027-01-06", "2026-01-06")]
    public void Onceki_vade_bir_donem_geriye_gider(string periyot, int gun, string vade, string beklenen) =>
        Assert.Equal(G(beklenen), TekrarEdenIslemService.OncekiVade(new TekrarEdenIslem { Periyot = periyot, IslemGunu = gun }, G(vade)));

    [Fact]
    public void Gec_acilista_icinde_bulunulan_ay_atlanmaz() =>
        Assert.Equal(["2026-12-25", "2027-01-25"], Isle("Aylik", 25, G("2026-11-25"), "2027-01-02", "2027-01-31"));

    [Fact]
    public void Gunu_gelmemis_yeni_kural_uygulama_kapaliyken_kacmaz()
    {
        var son = TekrarEdenIslemService.IlkIslenmeTarihi("Aylik", 28, G("2026-12-23"), buDonemIsle: false, G("2026-12-23"));
        Assert.Equal(["2026-12-28"], Isle("Aylik", 28, son, "2027-01-10", "2027-01-10"));
    }

    [Theory]
    [InlineData("Aylik", 5, "2026-06-05", "2026-12-05")]
    [InlineData("Haftalik", 1, "2026-10-01", "2026-12-24")]
    [InlineData("Yillik", 10, "2023-03-10", "2026-03-10")]
    [InlineData("Aylik", 25, "2026-11-25", null)]
    public void Duraklatilan_kural_acilinca_eski_donemler_yazilmaz(string periyot, int gun, string son, string? beklenen)
    {
        var kural = new TekrarEdenIslem { Periyot = periyot, IslemGunu = gun, SonIslenmeTarihi = G(son) };
        var devam = TekrarEdenIslemService.DevamTarihi(kural, G("2026-12-24"));
        Assert.Equal(beklenen is null ? [] : [beklenen], Isle(periyot, gun, devam, "2026-12-24", "2026-12-24"));
    }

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
