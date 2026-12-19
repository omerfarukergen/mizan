using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models;
using Mizan.Models.ViewModels;

namespace Mizan.Controllers
{
    [Authorize]
    public class GorevController : Controller
    {
        private readonly MizanDbContext _context;

        public GorevController(MizanDbContext context)
        {
            _context = context;
        }

        private int AktifKullaniciId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        public async Task<IActionResult> Index(
            string? arama,
            int? kategoriId,
            string? oncelik,
            string? durumFiltre,
            int sayfa = 1)
        {
            const int pageSize = 8;
            if (sayfa < 1) sayfa = 1;

            var kullaniciId = AktifKullaniciId;
            var sorgu = _context.Gorevler
                .AsNoTracking()
                .Include(g => g.Kategori)
                .Where(g => g.KullaniciId == kullaniciId && g.Durum == 1);

            if (!string.IsNullOrWhiteSpace(arama))
            {
                var q = arama.Trim();
                sorgu = sorgu.Where(g => g.Baslik.Contains(q) || (g.Aciklama != null && g.Aciklama.Contains(q)));
            }

            if (kategoriId.HasValue)
            {
                sorgu = sorgu.Where(g => g.KategoriId == kategoriId.Value);
            }

            if (!string.IsNullOrWhiteSpace(oncelik))
            {
                sorgu = sorgu.Where(g => g.Oncelik == oncelik);
            }

            if (durumFiltre == "aktif")
            {
                sorgu = sorgu.Where(g => !g.TamamlandiMi);
            }
            else if (durumFiltre == "tamamlanan")
            {
                sorgu = sorgu.Where(g => g.TamamlandiMi);
            }

            var toplam = await sorgu.CountAsync();
            var kayitlar = await sorgu
                .OrderBy(g => g.TamamlandiMi)
                .ThenBy(g => g.SonTarih ?? DateTime.MaxValue)
                .ThenByDescending(g => g.Id)
                .Skip((sayfa - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var model = new PagedListViewModel<Gorev>
            {
                Items = kayitlar,
                CurrentPage = sayfa,
                PageSize = pageSize,
                TotalCount = toplam
            };

            ViewBag.Arama = arama;
            ViewBag.KategoriId = kategoriId;
            ViewBag.Oncelik = oncelik;
            ViewBag.DurumFiltre = durumFiltre;
            await KategorileriYukleAsync(kategoriId);

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Olustur()
        {
            await KategorileriYukleAsync();
            return View(new Gorev { SonTarih = DateTime.Today, Oncelik = "Orta" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Olustur(Gorev model)
        {
            ModelState.Remove(nameof(model.Kullanici));
            ModelState.Remove(nameof(model.Kategori));

            if (!ModelState.IsValid)
            {
                await KategorileriYukleAsync(model.KategoriId);
                return View(model);
            }

            model.KullaniciId = AktifKullaniciId;
            model.Durum = 1;

            _context.Gorevler.Add(model);
            await _context.SaveChangesAsync();

            TempData["Mesaj"] = "Görev eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var gorev = await _context.Gorevler
                .FirstOrDefaultAsync(g => g.Id == id && g.KullaniciId == AktifKullaniciId && g.Durum == 1);

            if (gorev == null)
            {
                return NotFound();
            }

            await KategorileriYukleAsync(gorev.KategoriId);
            return View(gorev);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, Gorev model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            ModelState.Remove(nameof(model.Kullanici));
            ModelState.Remove(nameof(model.Kategori));

            var mevcut = await _context.Gorevler
                .FirstOrDefaultAsync(g => g.Id == id && g.KullaniciId == AktifKullaniciId && g.Durum == 1);

            if (mevcut == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                await KategorileriYukleAsync(model.KategoriId);
                return View(model);
            }

            mevcut.Baslik = model.Baslik.Trim();
            mevcut.Aciklama = model.Aciklama;
            mevcut.SonTarih = model.SonTarih;
            if (mevcut.HatirlatmaZamani != model.HatirlatmaZamani)
            {
                mevcut.HatirlatmaZamani = model.HatirlatmaZamani;
                mevcut.MailGonderildiMi = false;
            }
            mevcut.Oncelik = model.Oncelik;
            mevcut.KategoriId = model.KategoriId;
            mevcut.TamamlandiMi = model.TamamlandiMi;

            await _context.SaveChangesAsync();

            TempData["Mesaj"] = "Görev güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var gorev = await _context.Gorevler
                .FirstOrDefaultAsync(g => g.Id == id && g.KullaniciId == AktifKullaniciId && g.Durum == 1);

            if (gorev != null)
            {
                gorev.Durum = 0;
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Görev kaldırıldı.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<JsonResult> TamamlandiGuncelle(int id)
        {
            var kullaniciId = AktifKullaniciId;
            var gorev = await _context.Gorevler
                .FirstOrDefaultAsync(g => g.Id == id && g.KullaniciId == kullaniciId && g.Durum == 1);

            if (gorev == null)
            {
                return Json(new { success = false, message = "Görev bulunamadı." });
            }

            gorev.TamamlandiMi = !gorev.TamamlandiMi;
            await _context.SaveChangesAsync();

            var bekleyenSayisi = await _context.Gorevler
                .AsNoTracking()
                .CountAsync(g => g.KullaniciId == kullaniciId && g.Durum == 1 && !g.TamamlandiMi);

            return Json(new
            {
                success = true,
                tamamlandiMi = gorev.TamamlandiMi,
                bekleyenSayisi
            });
        }

        private async Task KategorileriYukleAsync(int? seciliId = null)
        {
            var kategoriler = await _context.Kategoriler
                .AsNoTracking()
                .Where(k => k.Tur == "Gorev" && k.Durum == 1)
                .OrderBy(k => k.KategoriAdi)
                .ToListAsync();

            ViewBag.Kategoriler = new SelectList(kategoriler, "Id", "KategoriAdi", seciliId);
        }
    }
}
