using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models;
using Mizan.Models.ViewModels;
using Mizan.Services;

namespace Mizan.Controllers
{
    public class AliskanlikController : MizanBaseController
    {
        private readonly MizanDbContext _context;

        public AliskanlikController(MizanDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var bugun = DateTime.Today;
            var aliskanliklar = await _context.Aliskanliklar
                .Where(a => a.KullaniciId == AktifKullaniciId && a.Durum == 1)
                .OrderBy(a => a.Id)
                .Select(a => new { a.Id, a.Ad, a.HedefGunSayisi, Gunler = a.Kayitlar.Where(k => k.TamamlandiMi).Select(k => k.Tarih).ToList() })
                .ToListAsync();

            return View(new AliskanliklarViewModel
            {
                Bugun = bugun,
                Kartlar = aliskanliklar.Select(a =>
                {
                    var gunler = a.Gunler.Select(g => g.Date).ToHashSet();
                    return new AliskanlikKarti(a.Id, a.Ad, a.HedefGunSayisi, SeriHelper.Guncel(gunler, bugun), SeriHelper.EnUzun(gunler), gunler);
                }).ToList()
            });
        }

        [HttpGet]
        public IActionResult Olustur()
        {
            return View(new Aliskanlik());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Olustur([Bind("Ad,HedefGunSayisi")] Aliskanlik model)
        {
            if (!ModelState.IsValid) return View(model);

            model.Ad = model.Ad.Trim();
            model.KullaniciId = AktifKullaniciId;
            _context.Aliskanliklar.Add(model);
            await _context.SaveChangesAsync();

            TempData["Mesaj"] = "Alışkanlık eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var aliskanlik = await BulAsync(id);
            return aliskanlik == null ? NotFound() : View(aliskanlik);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, [Bind("Id,Ad,HedefGunSayisi")] Aliskanlik model)
        {
            if (id != model.Id) return BadRequest();

            var mevcut = await BulAsync(id);
            if (mevcut == null) return NotFound();
            if (!ModelState.IsValid) return View(model);

            mevcut.Ad = model.Ad.Trim();
            mevcut.HedefGunSayisi = model.HedefGunSayisi;
            await _context.SaveChangesAsync();

            TempData["Mesaj"] = "Alışkanlık kaydedildi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var mevcut = await BulAsync(id);
            if (mevcut != null)
            {
                mevcut.Durum = 0;
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Alışkanlık kaldırıldı.";
            }

            return RedirectToAction(nameof(Index));
        }

        /// <summary>Verilen günü, gün verilmezse bugünü işaretler ya da işaretini kaldırır.</summary>
        [HttpPost]
        public async Task<JsonResult> GunToggle(int id, DateTime? tarih)
        {
            var gun = (tarih ?? DateTime.Today).Date;
            if (gun > DateTime.Today) return AjaxHata("Gelecek bir gün işaretlenemez.");
            if (await BulAsync(id) == null) return AjaxHata("Alışkanlık bulunamadı.");

            var kayit = await _context.AliskanlikKayitlari.FirstOrDefaultAsync(k => k.AliskanlikId == id && k.Tarih == gun);
            if (kayit == null)
            {
                kayit = new AliskanlikKayit { AliskanlikId = id, Tarih = gun };
                _context.AliskanlikKayitlari.Add(kayit);
            }
            kayit.TamamlandiMi = !kayit.TamamlandiMi;
            await _context.SaveChangesAsync();

            return Json(new { success = true, tamamlandiMi = kayit.TamamlandiMi });
        }

        private Task<Aliskanlik?> BulAsync(int id) =>
            _context.Aliskanliklar.FirstOrDefaultAsync(a => a.Id == id && a.KullaniciId == AktifKullaniciId && a.Durum == 1);
    }
}
