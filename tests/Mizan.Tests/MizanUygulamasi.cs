using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Mizan.Data;
using Mizan.Models;

namespace Mizan.Tests;

/// <summary>
/// Uygulamayı bellek içi veritabanı ve geçici wwwroot ile ayağa kaldırır.
/// Arka plan servisleri kapalı, e-posta/Gemini anahtarları boştur; gerçek veriye veya ağa dokunmaz.
/// </summary>
public class MizanUygulamasi : WebApplicationFactory<Program>
{
    private readonly string _ortam;
    private readonly string _veritabani = Guid.NewGuid().ToString();

    public string KokKlasor { get; } = Directory.CreateTempSubdirectory("mizan-test-").FullName;
    public string WebKoku => Path.Combine(KokKlasor, "wwwroot");

    public MizanUygulamasi(string ortam = "Testing")
    {
        _ortam = ortam;
        Directory.CreateDirectory(WebKoku);

        // Hatalar Türkçe kültürde ortaya çıktığı için testler her makinede tr-TR ile koşar
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_ortam);
        builder.UseWebRoot(WebKoku);
        builder.ConfigureAppConfiguration(c => c.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:MizanDb"] = "",
            ["GeminiSettings:ApiKey"] = "",
            ["EmailSettings:ResendApiKey"] = "",
            ["EmailSettings:SenderEmail"] = "",
            ["EmailSettings:AppPassword"] = ""
        }));
        builder.ConfigureServices(s =>
        {
            foreach (var h in s.Where(d => d.ServiceType == typeof(IHostedService)
                                           && d.ImplementationType?.Assembly == typeof(Program).Assembly).ToList())
                s.Remove(h);

            s.RemoveAll<DbContextOptions<MizanDbContext>>();
            s.RemoveAll<IDbContextOptionsConfiguration<MizanDbContext>>();
            s.AddDbContext<MizanDbContext>(o => o.UseInMemoryDatabase(_veritabani));
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var kapsam = host.Services.CreateScope();
        kapsam.ServiceProvider.GetRequiredService<MizanDbContext>().Database.EnsureCreated();
        return host;
    }

    public T Db<T>(Func<MizanDbContext, T> islem)
    {
        using var kapsam = Services.CreateScope();
        return islem(kapsam.ServiceProvider.GetRequiredService<MizanDbContext>());
    }

    public Tarayici YeniTarayici() => new(CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost")
    }));

    /// <summary>Kayıt formundan yeni kullanıcı açar; dönen tarayıcı oturum açmış durumdadır.</summary>
    public async Task<(Tarayici Tarayici, int Id)> KullaniciAcAsync(string ad, string parola = "guclu-parola-1", string rol = "User")
    {
        var t = YeniTarayici();
        await t.FormGonderAsync("/Account/Register", "/Account/Register",
            ("AdSoyad", ad), ("KullaniciAdi", ad), ("Parola", parola), ("ParolaTekrar", parola));

        var id = Db(d =>
        {
            var k = d.Kullanicilar.Single(x => x.KullaniciAdi == ad);
            k.Rol = rol;
            d.SaveChanges();
            return k.Id;
        });

        if (rol != "User")
        {
            t = YeniTarayici();
            await t.GirisAsync(ad, parola);
        }

        return (t, id);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(KokKlasor)) Directory.Delete(KokKlasor, recursive: true);
    }
}

/// <summary>Formları gerçek tarayıcı gibi, sayfadaki gizli alanlarıyla birlikte gönderir.</summary>
public partial class Tarayici(HttpClient istemci)
{
    public Task<HttpResponseMessage> GetAsync(string yol) => istemci.GetAsync(yol);

    public async Task<string> MetinAsync(string yol)
    {
        var yanit = await istemci.GetAsync(yol);
        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
        return await yanit.Content.ReadAsStringAsync();
    }

    public Task<HttpResponseMessage> GirisAsync(string ad, string parola) =>
        FormGonderAsync("/Account/Login", "/Account/Login", ("KullaniciAdi", ad), ("Parola", parola), ("BeniHatirla", "false"));

    public Task<HttpResponseMessage> FormGonderAsync(string sayfa, string aksiyon, params (string Ad, string Deger)[] alanlar) =>
        DosyaliFormGonderAsync(sayfa, aksiyon, null, alanlar);

    public async Task<HttpResponseMessage> DosyaliFormGonderAsync(string sayfa, string aksiyon,
        (string Alan, string Ad, byte[] Icerik)? dosya, params (string Ad, string Deger)[] alanlar)
    {
        var html = await MetinAsync(sayfa);
        var form = FormDeseni().Matches(html)
            .Select(m => m.Value)
            .FirstOrDefault(f => Regex.IsMatch(f, $"""^<form[^>]*action="{Regex.Escape(aksiyon)}["?]"""));
        Assert.True(form != null, $"{sayfa} sayfasında {aksiyon} formu bulunamadı.");

        var icerik = new MultipartFormDataContent();
        foreach (Match m in GizliAlanDeseni().Matches(form!))
        {
            var ad = Regex.Match(m.Value, "name=\"([^\"]*)\"").Groups[1].Value;
            if (alanlar.Any(a => a.Ad == ad)) continue;
            icerik.Add(new StringContent(WebUtility.HtmlDecode(Regex.Match(m.Value, "value=\"([^\"]*)\"").Groups[1].Value)), ad);
        }
        foreach (var (ad, deger) in alanlar) icerik.Add(new StringContent(deger), ad);
        if (dosya is { } d) icerik.Add(new ByteArrayContent(d.Icerik), d.Alan, d.Ad);

        return await istemci.PostAsync(aksiyon, icerik);
    }

    public async Task<HttpResponseMessage> AjaxAsync(string yol, string? jeton = null, object? govde = null)
    {
        var istek = new HttpRequestMessage(HttpMethod.Post, yol);
        istek.Headers.Add("Accept", "application/json");
        if (jeton != null) istek.Headers.Add("RequestVerificationToken", jeton);
        if (govde != null) istek.Content = System.Net.Http.Json.JsonContent.Create(govde);
        return await istemci.SendAsync(istek);
    }

    public async Task<string> JetonAsync(string sayfa) =>
        Regex.Match(await MetinAsync(sayfa), "name=\"csrf-token\" content=\"([^\"]+)\"").Groups[1].Value;

    [GeneratedRegex("<form.*?</form>", RegexOptions.Singleline)]
    private static partial Regex FormDeseni();

    [GeneratedRegex("<input[^>]*type=\"hidden\"[^>]*>")]
    private static partial Regex GizliAlanDeseni();
}
