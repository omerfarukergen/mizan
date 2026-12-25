using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models;
using Mizan.Services;

var builder = WebApplication.CreateBuilder(args);

// Global CSRF koruması (Formlar + AJAX RequestVerificationToken başlığı)
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "RequestVerificationToken";
});

// MVC servisleri (tüm POST/PUT/DELETE isteklerinde otomatik anti-forgery doğrulaması)
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.Filters.Add(new ParolaDegistirmeFiltresi());
});

// PBKDF2 parola hashleyici (yerleşik Identity PasswordHasher)
builder.Services.AddScoped<IPasswordHasher<Kullanici>, PasswordHasher<Kullanici>>();

// Giriş denemesi sınırı (kaba kuvvet koruması)
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<GirisDenemeSinirlayici>();

// Entity Framework Core - MS SQL Server (Code First)
builder.Services.AddDbContext<MizanDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("MizanDb")));

// Cookie tabanlı kimlik doğrulama
builder.Services.AddAuthentication("CookieAuth")
    .AddCookie("CookieAuth", options =>
    {
        options.Cookie.Name = "Mizan.Auth";
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
        // Her istekte hesabın hâlâ aktif, rolünün ve parolasının aynı olduğunu doğrula
        // (pasife alınan ya da parolası değişen hesabın öteki oturumları anında düşer)
        options.Events.OnValidatePrincipal = async context =>
        {
            var iptal = context.HttpContext.RequestAborted;
            try
            {
                var db = context.HttpContext.RequestServices.GetRequiredService<MizanDbContext>();
                var rol = context.Principal?.FindFirstValue(ClaimTypes.Role);
                var parola = int.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                    ? await db.Kullanicilar.Where(k => k.Id == id && k.Durum == 1 && k.Rol == rol).Select(k => k.Parola).FirstOrDefaultAsync(iptal)
                    : null;
                var gecerli = parola != null && context.Principal!.HasClaim(OturumDamgasi.ClaimTuru, OturumDamgasi.Hesapla(parola));

                if (!gecerli)
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync("CookieAuth");
                }
            }
            catch (Exception ex) when (!iptal.IsCancellationRequested)
            {
                // Veritabanına ulaşılamıyorsa bu istek için oturumu geçersiz say; çerez silinmez
                context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>()
                    .LogError(ex, "Oturum doğrulaması yapılamadı.");
                context.RejectPrincipal();
            }
        };
        options.Events.OnRedirectToLogin = context =>
        {
            var accept = context.Request.Headers.Accept.ToString();
            if (accept.Contains("application/json", StringComparison.OrdinalIgnoreCase) &&
                !accept.Contains("text/html", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            }
            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        };
    });

builder.Services.AddAuthorization();

// Aşamalı Asistan Mimarisi: Gemini API (Options + HttpClient) -> Hata/boş anahtarda otomatik YerelAsistanService fallback
builder.Services.Configure<GeminiSettings>(builder.Configuration.GetSection("GeminiSettings"));
builder.Services.AddHttpClient("GeminiApi");
builder.Services.AddScoped<IAsistanSorguService, AsistanSorguService>();
builder.Services.AddScoped<YerelAsistanService>();
builder.Services.AddScoped<IAsistanService, GeminiAsistanService>();

// E-posta, Tekrar Eden İşlemler, Finans, Panel ve Otomatik Görev Hatırlatma Servisleri
builder.Services.AddHttpClient();
builder.Services.AddScoped<IEmailService, SmtpEmailService>();
builder.Services.AddScoped<ITekrarEdenIslemService, TekrarEdenIslemService>();
builder.Services.AddScoped<IFinansService, FinansService>();
builder.Services.AddScoped<IPanelService, PanelService>();
builder.Services.AddScoped<IHaftaService, HaftaService>();
builder.Services.AddHostedService<HatirlatmaBackgroundService>();

// V6/V7: Mizan Radar (RSS + Gemini/Yerel Analiz + 3 Slot Bülten & Retention Arka Plan Servisi)
builder.Services.Configure<RadarSettings>(builder.Configuration.GetSection("RadarSettings"));
builder.Services.AddHttpClient("RadarRss", client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddScoped<RssToplayiciService>();
builder.Services.AddScoped<RadarAnalizService>();
builder.Services.AddScoped<RadarTaramaKoordinatorService>();
builder.Services.AddHostedService<RadarBackgroundService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles(new StaticFileOptions { FileProvider = new StatikDosyaSaglayici(app.Environment.WebRootPath) });
app.UseStatusCodePagesWithReExecute("/Home/DurumKodu/{0}");
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Ajanda}/{action=Index}/{id?}");

app.Run();
