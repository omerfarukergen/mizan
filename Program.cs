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
});

// PBKDF2 parola hashleyici (yerleşik Identity PasswordHasher)
builder.Services.AddScoped<IPasswordHasher<Kullanici>, PasswordHasher<Kullanici>>();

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
app.UseStaticFiles();
app.UseStatusCodePagesWithReExecute("/Home/DurumKodu/{0}");
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Ajanda}/{action=Index}/{id?}");

app.Run();
