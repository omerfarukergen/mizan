using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;

namespace Mizan.Controllers
{
    [Authorize]
    public class BildirimController : Controller
    {
        private readonly MizanDbContext _context;

        public BildirimController(MizanDbContext context)
        {
            _context = context;
        }

        private int AktifKullaniciId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        public async Task<JsonResult> SonBildirimler()
        {
            var kullaniciId = AktifKullaniciId;
            var okunmamisSayisi = await _context.Bildirimler
                .AsNoTracking()
                .CountAsync(b => b.KullaniciId == kullaniciId && !b.OkunduMu);

            var bildirimler = await _context.Bildirimler
                .AsNoTracking()
                .Where(b => b.KullaniciId == kullaniciId)
                .OrderByDescending(b => b.OlusturmaTarihi)
                .Take(12)
                .Select(b => new
                {
                    id = b.Id,
                    baslik = b.Baslik,
                    mesaj = b.Mesaj,
                    tur = b.Tur,
                    okunduMu = b.OkunduMu,
                    tarih = b.OlusturmaTarihi.ToString("dd MMM HH:mm"),
                    ilgiliUrl = b.IlgiliUrl ?? "/Ajanda/Index"
                })
                .ToListAsync();

            return Json(new { success = true, okunmamisSayisi, bildirimler });
        }

        [HttpPost]
        public async Task<JsonResult> OkunduYap(int id)
        {
            var kullaniciId = AktifKullaniciId;
            var bildirim = await _context.Bildirimler
                .FirstOrDefaultAsync(b => b.Id == id && b.KullaniciId == kullaniciId);

            if (bildirim != null && !bildirim.OkunduMu)
            {
                bildirim.OkunduMu = true;
                await _context.SaveChangesAsync();
            }

            var okunmamisSayisi = await _context.Bildirimler
                .AsNoTracking()
                .CountAsync(b => b.KullaniciId == kullaniciId && !b.OkunduMu);

            return Json(new { success = true, okunmamisSayisi });
        }

        [HttpPost]
        public async Task<JsonResult> TumunuOkunduYap()
        {
            var kullaniciId = AktifKullaniciId;
            var okunmamislar = await _context.Bildirimler
                .Where(b => b.KullaniciId == kullaniciId && !b.OkunduMu)
                .ToListAsync();

            foreach (var b in okunmamislar) b.OkunduMu = true;
            if (okunmamislar.Count > 0) await _context.SaveChangesAsync();

            return Json(new { success = true, okunmamisSayisi = 0 });
        }
    }
}
