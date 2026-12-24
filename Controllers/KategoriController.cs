using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models;

namespace Mizan.Controllers
{
    [Authorize(Roles = "Admin")]
    public class KategoriController : MizanBaseController
    {
        public static readonly Dictionary<string, string> Turler = new()
        {
            ["Harcama"] = "Gider", ["Gelir"] = "Gelir", ["Gorev"] = "Görev", ["Not"] = "Not"
        };

        private readonly MizanDbContext _context;

        public KategoriController(MizanDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            return View(await _context.Kategoriler
                .AsNoTracking()
                .Where(k => k.KullaniciId == null)
                .OrderBy(k => k.KategoriAdi)
                .ToListAsync());
        }

        [HttpGet]
        public IActionResult Olustur(string? tur)
        {
            return View(new Kategori { Tur = Turler.ContainsKey(tur ?? "") ? tur! : "Not", Durum = 1 });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Olustur(
            [Bind("KategoriAdi,Tur,Ikon,Renk,AylikButceLimiti")] Kategori model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            model.KategoriAdi = model.KategoriAdi.Trim();
            model.Ikon = string.IsNullOrWhiteSpace(model.Ikon) ? "🏷️" : model.Ikon.Trim();
            model.Renk = string.IsNullOrWhiteSpace(model.Renk) ? "#71717a" : model.Renk.Trim();
            model.AylikButceLimiti = model.Tur == "Harcama" ? model.AylikButceLimiti : null;
            model.Durum = 1;

            _context.Kategoriler.Add(model);
            await _context.SaveChangesAsync();

            TempData["Mesaj"] = "Kategori eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var kategori = await GenelKategoriAsync(id);
            return kategori == null ? NotFound() : View(kategori);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(
            int id,
            [Bind("Id,KategoriAdi,Tur,Ikon,Renk,AylikButceLimiti,Durum")] Kategori model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var mevcut = await GenelKategoriAsync(id);
            if (mevcut == null)
            {
                return NotFound();
            }

            mevcut.KategoriAdi = model.KategoriAdi.Trim();
            mevcut.Tur = model.Tur;
            mevcut.Ikon = string.IsNullOrWhiteSpace(model.Ikon) ? "🏷️" : model.Ikon.Trim();
            mevcut.Renk = string.IsNullOrWhiteSpace(model.Renk) ? "#71717a" : model.Renk.Trim();
            mevcut.AylikButceLimiti = model.Tur == "Harcama" ? model.AylikButceLimiti : null;
            mevcut.Durum = model.Durum;

            await _context.SaveChangesAsync();

            TempData["Mesaj"] = "Kategori kaydedildi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<JsonResult> DurumGuncelle(int id)
        {
            var kategori = await GenelKategoriAsync(id);
            if (kategori == null)
            {
                return Json(new { success = false, message = "Kategori bulunamadı." });
            }

            kategori.Durum = kategori.Durum == 1 ? 0 : 1;
            await _context.SaveChangesAsync();

            return Json(new { success = true, durum = kategori.Durum });
        }

        /// <summary>Kullanıcıların kendi açtığı kategoriler buradan görülmez ve değiştirilmez.</summary>
        private Task<Kategori?> GenelKategoriAsync(int id) =>
            _context.Kategoriler.FirstOrDefaultAsync(k => k.Id == id && k.KullaniciId == null);
    }
}
