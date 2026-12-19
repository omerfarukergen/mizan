using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models;
using Mizan.Models.ViewModels;

namespace Mizan.Controllers
{
    [Authorize]
    public class AliskanlikController : Controller
    {
        private readonly MizanDbContext _context;

        public AliskanlikController(MizanDbContext context)
        {
            _context = context;
        }

        private int AktifKullaniciId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var kullaniciId = AktifKullaniciId;
            var bugun = DateTime.Today;
            var baslangic = bugun.AddDays(-13);

            var aliskanliklar = await _context.Aliskanliklar
                .AsNoTracking()
                .Include(a => a.Kayitlar)
                .Where(a => a.KullaniciId == kullaniciId && a.Durum == 1)
                .OrderBy(a => a.Id)
                .ToListAsync();

            var kartlar = aliskanliklar.Select(a =>
            {
                var tamamlananGunler = a.Kayitlar
                    .Where(k => k.TamamlandiMi)
                    .Select(k => k.Tarih.Date)
                    .ToHashSet();

                var son14 = Enumerable.Range(0, 14)
                    .Select(i =>
                    {
                        var gun = baslangic.AddDays(i);
                        return new AliskanlikGunDurum
                        {
                            Tarih = gun,
                            TamamlandiMi = tamamlananGunler.Contains(gun)
                        };
                    })
                    .ToList();

                return new AliskanlikKartViewModel
                {
                    Aliskanlik = a,
                    BugunTamamlandi = tamamlananGunler.Contains(bugun),
                    GuncelSeri = SeriHesapla(tamamlananGunler, bugun),
                    Son14Gun = son14
                };
            }).ToList();

            return View(kartlar);
        }

        [HttpGet]
        public IActionResult Olustur()
        {
            return View(new Aliskanlik { HedefGunSayisi = 21, Ikon = "✦" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Olustur(Aliskanlik model)
        {
            ModelState.Remove(nameof(model.Kullanici));
            ModelState.Remove(nameof(model.Kayitlar));

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            model.Ad = model.Ad.Trim();
            model.Ikon = string.IsNullOrWhiteSpace(model.Ikon) ? "✦" : model.Ikon.Trim();
            model.KullaniciId = AktifKullaniciId;
            model.Durum = 1;

            _context.Aliskanliklar.Add(model);
            await _context.SaveChangesAsync();

            TempData["Mesaj"] = "Alışkanlık eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var aliskanlik = await _context.Aliskanliklar
                .FirstOrDefaultAsync(a => a.Id == id && a.KullaniciId == AktifKullaniciId && a.Durum == 1);

            if (aliskanlik == null)
                return NotFound();

            return View(aliskanlik);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, Aliskanlik model)
        {
            if (id != model.Id)
                return BadRequest();

            ModelState.Remove(nameof(model.Kullanici));
            ModelState.Remove(nameof(model.Kayitlar));

            var mevcut = await _context.Aliskanliklar
                .FirstOrDefaultAsync(a => a.Id == id && a.KullaniciId == AktifKullaniciId && a.Durum == 1);

            if (mevcut == null)
                return NotFound();

            if (!ModelState.IsValid)
                return View(model);

            mevcut.Ad = model.Ad.Trim();
            mevcut.Ikon = string.IsNullOrWhiteSpace(model.Ikon) ? "✦" : model.Ikon.Trim();
            mevcut.HedefGunSayisi = model.HedefGunSayisi;

            await _context.SaveChangesAsync();

            TempData["Mesaj"] = "Alışkanlık güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var mevcut = await _context.Aliskanliklar
                .FirstOrDefaultAsync(a => a.Id == id && a.KullaniciId == AktifKullaniciId && a.Durum == 1);

            if (mevcut != null)
            {
                mevcut.Durum = 0;
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Alışkanlık pasife alındı.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<JsonResult> BugunToggle(int id)
        {
            return await TarihToggleInternalAsync(id, DateTime.Today);
        }

        [HttpPost]
        public async Task<JsonResult> GunToggle(int id, DateTime tarih)
        {
            return await TarihToggleInternalAsync(id, tarih.Date);
        }

        private async Task<JsonResult> TarihToggleInternalAsync(int id, DateTime tarih)
        {
            var kullaniciId = AktifKullaniciId;
            var aliskanlik = await _context.Aliskanliklar
                .Include(a => a.Kayitlar)
                .FirstOrDefaultAsync(a => a.Id == id && a.KullaniciId == kullaniciId && a.Durum == 1);

            if (aliskanlik == null)
            {
                return Json(new { success = false, message = "Alışkanlık bulunamadı." });
            }

            var kayit = aliskanlik.Kayitlar.FirstOrDefault(k => k.Tarih.Date == tarih.Date);
            if (kayit == null)
            {
                kayit = new AliskanlikKayit
                {
                    AliskanlikId = aliskanlik.Id,
                    Tarih = tarih.Date,
                    TamamlandiMi = true
                };
                _context.AliskanlikKayitlari.Add(kayit);
                aliskanlik.Kayitlar.Add(kayit);
            }
            else
            {
                kayit.TamamlandiMi = !kayit.TamamlandiMi;
            }

            await _context.SaveChangesAsync();

            var tamamlananGunler = aliskanlik.Kayitlar
                .Where(k => k.TamamlandiMi)
                .Select(k => k.Tarih.Date)
                .ToHashSet();

            var seri = SeriHesapla(tamamlananGunler, DateTime.Today);

            return Json(new
            {
                success = true,
                tamamlandiMi = kayit.TamamlandiMi,
                guncelSeri = seri
            });
        }

        public static int SeriHesapla(HashSet<DateTime> tamamlananGunler, DateTime bugun)
        {
            int seri = 0;
            var kontrolGunu = tamamlananGunler.Contains(bugun.Date)
                ? bugun.Date
                : bugun.Date.AddDays(-1);

            while (tamamlananGunler.Contains(kontrolGunu))
            {
                seri++;
                kontrolGunu = kontrolGunu.AddDays(-1);
            }

            return seri;
        }
    }
}
