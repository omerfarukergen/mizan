using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Services;

var builder = WebApplication.CreateBuilder(args);

// MVC servisleri
builder.Services.AddControllersWithViews();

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
    });

builder.Services.AddAuthorization();

// Aşamalı Asistan Mimarisi:
// 1. Aşama: Yerel yedek mod. İleride yalnızca bu satır değiştirilerek API servisine (ör. GeminiAsistanService) geçilebilir.
builder.Services.AddScoped<IAsistanService, YerelAsistanService>();

// E-posta, Tekrar Eden İşlemler ve Otomatik Görev Hatırlatma Arka Plan Servisi
builder.Services.AddHttpClient();
builder.Services.AddScoped<IEmailService, SmtpEmailService>();
builder.Services.AddScoped<ITekrarEdenIslemService, TekrarEdenIslemService>();
builder.Services.AddHostedService<HatirlatmaBackgroundService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Ajanda/Index");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Ajanda}/{action=Index}/{id?}");

app.Run();
