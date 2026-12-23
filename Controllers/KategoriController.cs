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
        private readonly MizanDbContext _context;

        public KategoriController(MizanDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? tur)
        {
            var sorgu = _context.Kategoriler
                .AsNoTracking()
                .Where(k => k.KullaniciId == null);

            if (!string.IsNullOrWhiteSpace(tur))
            {
                sorgu = sorgu.Where(k => k.Tur == tur);
            }

            var kategoriler = await sorgu
                .OrderBy(k => k.Tur)
                .ThenBy(k => k.KategoriAdi)
                .ToListAsync();

            ViewBag.Tur = tur;
            return View(kategoriler);
        }

        [HttpGet]
        public IActionResult Olustur()
        {
            return View(new Kategori { Tur = "Not", Durum = 1 });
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
            model.Durum = 1;

            _context.Kategoriler.Add(model);
            await _context.SaveChangesAsync();

            TempData["Mesaj"] = "Kategori eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var kategori = await _context.Kategoriler.FindAsync(id);
            if (kategori == null)
            {
                return NotFound();
            }

            return View(kategori);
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

            var mevcut = await _context.Kategoriler.FindAsync(id);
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

            TempData["Mesaj"] = "Kategori güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<JsonResult> DurumGuncelle(int id)
        {
            var kategori = await _context.Kategoriler.FindAsync(id);
            if (kategori == null)
            {
                return Json(new { success = false, message = "Kategori bulunamadı." });
            }

            kategori.Durum = kategori.Durum == 1 ? 0 : 1;
            await _context.SaveChangesAsync();

            return Json(new { success = true, durum = kategori.Durum });
        }
    }
}
