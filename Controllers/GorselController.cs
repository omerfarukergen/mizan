using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;

namespace Mizan.Controllers
{
    /// <summary>Yüklenen görselleri yalnızca sahibine gösterir; başkasının görseli de olmayan görsel gibi 404 döner.</summary>
    [Authorize]
    public class GorselController(MizanDbContext context, IWebHostEnvironment env) : Controller
    {
        [HttpGet("/FisImages/{ad}")]
        public async Task<IActionResult> Fis(string ad)
        {
            var (id, yol) = (KullaniciId, "/FisImages/" + ad);
            return Gonder(yol, await context.Harcamalar.AnyAsync(h => h.KullaniciId == id && h.FisResmiYolu == yol));
        }

        [HttpGet("/NotImages/{ad}")]
        public async Task<IActionResult> Not(string ad)
        {
            var (id, yol) = (KullaniciId, "/NotImages/" + ad);
            return Gonder(yol, await context.Notlar.AnyAsync(n =>
                n.KullaniciId == id && (n.KapakResmiYolu == yol || n.Gorseller.Any(g => g.DosyaYolu == yol))));
        }

        [HttpGet("/ProfileImages/{ad}")]
        public async Task<IActionResult> Profil(string ad)
        {
            var (id, yol) = (KullaniciId, "/ProfileImages/" + ad);
            return Gonder(yol, await context.Kullanicilar.AnyAsync(k => k.Id == id && k.ProfilResmiYolu == yol));
        }

        private int KullaniciId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        private IActionResult Gonder(string yol, bool sahibi)
        {
            var dosya = Path.Combine(env.WebRootPath, yol.TrimStart('/'));
            if (!sahibi || !System.IO.File.Exists(dosya)) return NotFound();

            Response.Headers.CacheControl = "private, max-age=86400";
            Response.Headers.XContentTypeOptions = "nosniff";
            return PhysicalFile(dosya, new FileExtensionContentTypeProvider().TryGetContentType(dosya, out var tur) ? tur : "application/octet-stream");
        }
    }
}
