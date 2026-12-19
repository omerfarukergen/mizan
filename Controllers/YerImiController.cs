using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models;

namespace Mizan.Controllers
{
    [Authorize]
    public class YerImiController : Controller
    {
        private readonly MizanDbContext _context;

        public YerImiController(MizanDbContext context)
        {
            _context = context;
        }

        private int AktifKullaniciId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpPost]
        public async Task<JsonResult> Ekle([FromBody] YerImiEkleRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Baslik) || string.IsNullOrWhiteSpace(request.Url))
            {
                return Json(new { success = false, message = "Başlık ve URL zorunludur." });
            }

            var url = request.Url.Trim();
            if (!url.StartsWith("/") && !url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                url = "https://" + url;
            }

            var kullaniciId = AktifKullaniciId;
            var maxSira = await _context.YerImleri
                .Where(y => y.KullaniciId == kullaniciId && y.Durum == 1)
                .MaxAsync(y => (int?)y.Sira) ?? 0;

            var yerImi = new YerImi
            {
                Baslik = request.Baslik.Trim(),
                Url = url,
                Ikon = string.IsNullOrWhiteSpace(request.Ikon) ? "🔗" : request.Ikon.Trim(),
                Sira = maxSira + 1,
                Durum = 1,
                KullaniciId = kullaniciId
            };

            _context.YerImleri.Add(yerImi);
            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                id = yerImi.Id,
                baslik = yerImi.Baslik,
                url = yerImi.Url,
                ikon = yerImi.Ikon
            });
        }

        [HttpPost]
        public async Task<JsonResult> Sil(int id)
        {
            var yerImi = await _context.YerImleri
                .FirstOrDefaultAsync(y => y.Id == id && y.KullaniciId == AktifKullaniciId && y.Durum == 1);

            if (yerImi == null) return Json(new { success = false });

            yerImi.Durum = 0;
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
    }

    public class YerImiEkleRequest
    {
        public string Baslik { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string? Ikon { get; set; }
    }
}
