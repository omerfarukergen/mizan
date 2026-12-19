using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models;
using Mizan.Models.ViewModels;
using Mizan.Services;

namespace Mizan.Controllers
{
    public class AccountController : Controller
    {
        private readonly MizanDbContext _context;
        private readonly IEmailService _emailService;

        public AccountController(MizanDbContext context, IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Ajanda");
            }

            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var kullanici = await _context.Kullanicilar
                .FirstOrDefaultAsync(k =>
                    k.KullaniciAdi == model.KullaniciAdi.Trim() &&
                    k.Parola == model.Parola &&
                    k.Durum == 1);

            if (kullanici == null)
            {
                ModelState.AddModelError(string.Empty, "Kullanıcı adı veya parola hatalı ya da hesap pasif durumda.");
                return View(model);
            }

            await SignInKullaniciAsync(kullanici, model.BeniHatirla);

            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return Redirect(model.ReturnUrl);
            }

            return RedirectToAction("Index", "Ajanda");
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Ajanda");
            }

            return View(new RegisterViewModel());
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var kullaniciAdi = model.KullaniciAdi.Trim();
            var mevcut = await _context.Kullanicilar.AnyAsync(k => k.KullaniciAdi == kullaniciAdi);
            if (mevcut)
            {
                ModelState.AddModelError(nameof(model.KullaniciAdi), "Bu kullanıcı adı zaten kullanılıyor.");
                return View(model);
            }

            var yeniKullanici = new Kullanici
            {
                AdSoyad = model.AdSoyad.Trim(),
                KullaniciAdi = kullaniciAdi,
                Parola = model.Parola,
                Rol = "User",
                Durum = 1
            };

            _context.Kullanicilar.Add(yeniKullanici);
            await _context.SaveChangesAsync();

            await SignInKullaniciAsync(yeniKullanici, true);
            return RedirectToAction("Index", "Ajanda");
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("CookieAuth");
            return RedirectToAction("Login", "Account");
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profil()
        {
            var kullaniciId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var kullanici = await _context.Kullanicilar.AsNoTracking().FirstOrDefaultAsync(k => k.Id == kullaniciId);
            if (kullanici == null) return NotFound();

            var model = new ProfilViewModel
            {
                AdSoyad = kullanici.AdSoyad ?? string.Empty,
                KullaniciAdi = kullanici.KullaniciAdi,
                Email = kullanici.Email,
                Rol = kullanici.Rol
            };

            return View(model);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profil(ProfilViewModel model)
        {
            var kullaniciId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var kullanici = await _context.Kullanicilar.FirstOrDefaultAsync(k => k.Id == kullaniciId);
            if (kullanici == null) return NotFound();

            model.KullaniciAdi = kullanici.KullaniciAdi;
            model.Rol = kullanici.Rol;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            kullanici.AdSoyad = model.AdSoyad.Trim();
            kullanici.Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim();
            await _context.SaveChangesAsync();

            await SignInKullaniciAsync(kullanici, true);
            TempData["Mesaj"] = "Profil bilgileriniz güncellendi.";
            return RedirectToAction(nameof(Profil));
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TestMailGonder()
        {
            var kullaniciId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var kullanici = await _context.Kullanicilar.AsNoTracking().FirstOrDefaultAsync(k => k.Id == kullaniciId);
            if (kullanici == null || string.IsNullOrWhiteSpace(kullanici.Email))
            {
                TempData["Mesaj"] = "Önce geçerli bir e-posta adresi kaydedin.";
                return RedirectToAction(nameof(Profil));
            }

            var html = $@"
<div style=""background:#121214;color:#f4f4f5;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',sans-serif;padding:28px;border-radius:12px;max-width:480px;margin:0 auto;border:1px solid #27272a;"">
  <div style=""font-size:12px;color:#a1a1aa;letter-spacing:0.06em;text-transform:uppercase;margin-bottom:8px;"">Mizan</div>
  <h2 style=""margin:0 0 10px;font-size:19px;color:#f4f4f5;"">Hatırlatma E-Postası Hazır ✓</h2>
  <p style=""margin:0;font-size:14px;color:#a1a1aa;line-height:1.6;"">Merhaba {kullanici.AdSoyad ?? kullanici.KullaniciAdi}, Mizan e-posta bildirimlerin başarıyla bağlandı. Görevlerine hatırlatma zamanı eklediğinde buraya otomatik bildirim gelecek.</p>
</div>";

            var basarili = await _emailService.SendEmailAsync(kullanici.Email, "Mizan — Test Hatırlatma E-Postası", html);
            TempData["Mesaj"] = basarili
                ? $"Test e-postası {kullanici.Email} adresine gönderildi."
                : "E-posta gönderilemedi. Konsol loglarını kontrol edin.";

            return RedirectToAction(nameof(Profil));
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Kullanicilar()
        {
            var kullanicilar = await _context.Kullanicilar
                .AsNoTracking()
                .OrderBy(k => k.Id)
                .ToListAsync();

            return View(kullanicilar);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<JsonResult> DurumGuncelle(int id)
        {
            var mevcutId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (id == mevcutId)
            {
                return Json(new { success = false, message = "Kendi hesabınızı pasif yapamazsınız." });
            }

            var kullanici = await _context.Kullanicilar.FindAsync(id);
            if (kullanici == null)
            {
                return Json(new { success = false, message = "Kullanıcı bulunamadı." });
            }

            kullanici.Durum = kullanici.Durum == 1 ? 0 : 1;
            await _context.SaveChangesAsync();

            return Json(new { success = true, durum = kullanici.Durum });
        }

        private async Task SignInKullaniciAsync(Kullanici kullanici, bool isPersistent)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, kullanici.Id.ToString()),
                new(ClaimTypes.Name, kullanici.KullaniciAdi),
                new("AdSoyad", string.IsNullOrWhiteSpace(kullanici.AdSoyad) ? kullanici.KullaniciAdi : kullanici.AdSoyad),
                new(ClaimTypes.Role, kullanici.Rol)
            };

            var identity = new ClaimsIdentity(claims, "CookieAuth");
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync("CookieAuth", principal, new AuthenticationProperties
            {
                IsPersistent = isPersistent,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
            });
        }
    }
}
