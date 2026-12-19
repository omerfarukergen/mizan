using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models.ViewModels;

namespace Mizan.Controllers
{
    [Authorize]
    public class CopKutusuController : Controller
    {
        private readonly MizanDbContext _context;
        private readonly IWebHostEnvironment _env;

        public CopKutusuController(MizanDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        private int AktifKullaniciId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var kullaniciId = AktifKullaniciId;

            var model = new CopKutusuViewModel
            {
                SilinenNotlar = await _context.Notlar
                    .AsNoTracking()
                    .Include(n => n.Kategori)
                    .Where(n => n.KullaniciId == kullaniciId && n.Durum == 0)
                    .OrderByDescending(n => n.GuncellemeTarihi)
                    .ToListAsync(),

                SilinenGorevler = await _context.Gorevler
                    .AsNoTracking()
                    .Include(g => g.Kategori)
                    .Where(g => g.KullaniciId == kullaniciId && g.Durum == 0)
                    .OrderByDescending(g => g.Id)
                    .ToListAsync(),

                SilinenIslemler = await _context.Harcamalar
                    .AsNoTracking()
                    .Include(h => h.Kategori)
                    .Where(h => h.KullaniciId == kullaniciId && h.Durum == 0)
                    .OrderByDescending(h => h.Tarih)
                    .ToListAsync()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GeriYukle(string tur, int id)
        {
            var kullaniciId = AktifKullaniciId;

            switch (tur)
            {
                case "not":
                    var notKaydi = await _context.Notlar.FirstOrDefaultAsync(n => n.Id == id && n.KullaniciId == kullaniciId && n.Durum == 0);
                    if (notKaydi != null) { notKaydi.Durum = 1; await _context.SaveChangesAsync(); }
                    break;
                case "gorev":
                    var gorev = await _context.Gorevler.FirstOrDefaultAsync(g => g.Id == id && g.KullaniciId == kullaniciId && g.Durum == 0);
                    if (gorev != null) { gorev.Durum = 1; await _context.SaveChangesAsync(); }
                    break;
                case "finans":
                    var islem = await _context.Harcamalar.FirstOrDefaultAsync(h => h.Id == id && h.KullaniciId == kullaniciId && h.Durum == 0);
                    if (islem != null) { islem.Durum = 1; await _context.SaveChangesAsync(); }
                    break;
            }

            TempData["Mesaj"] = "Kayıt geri yüklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KaliciSil(string tur, int id)
        {
            var kullaniciId = AktifKullaniciId;

            switch (tur)
            {
                case "not":
                    var notKaydi = await _context.Notlar
                        .Include(n => n.Gorseller)
                        .FirstOrDefaultAsync(n => n.Id == id && n.KullaniciId == kullaniciId && n.Durum == 0);
                    if (notKaydi != null)
                    {
                        var bagliGorevler = await _context.Gorevler.Where(g => g.NotKaydiId == notKaydi.Id).ToListAsync();
                        foreach (var bg in bagliGorevler) bg.NotKaydiId = null;

                        FizikselDosyaSil(notKaydi.KapakResmiYolu);
                        foreach (var g in notKaydi.Gorseller)
                        {
                            FizikselDosyaSil(g.DosyaYolu);
                        }
                        _context.Notlar.Remove(notKaydi);
                        await _context.SaveChangesAsync();
                    }
                    break;

                case "gorev":
                    var gorev = await _context.Gorevler.FirstOrDefaultAsync(g => g.Id == id && g.KullaniciId == kullaniciId && g.Durum == 0);
                    if (gorev != null)
                    {
                        var odakKayitlari = await _context.OdakOturumlari.Where(o => o.GorevId == gorev.Id).ToListAsync();
                        foreach (var o in odakKayitlari) o.GorevId = null;

                        _context.Gorevler.Remove(gorev);
                        await _context.SaveChangesAsync();
                    }
                    break;

                case "finans":
                    var islem = await _context.Harcamalar.FirstOrDefaultAsync(h => h.Id == id && h.KullaniciId == kullaniciId && h.Durum == 0);
                    if (islem != null)
                    {
                        FizikselDosyaSil(islem.FisResmiYolu);
                        _context.Harcamalar.Remove(islem);
                        await _context.SaveChangesAsync();
                    }
                    break;
            }

            TempData["Mesaj"] = "Kayıt kalıcı olarak silindi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Bosalt()
        {
            var kullaniciId = AktifKullaniciId;

            var notlar = await _context.Notlar.Include(n => n.Gorseller)
                .Where(n => n.KullaniciId == kullaniciId && n.Durum == 0).ToListAsync();
            var notIdler = notlar.Select(n => n.Id).ToList();
            if (notIdler.Count > 0)
            {
                var bagliGorevler = await _context.Gorevler
                    .Where(g => g.NotKaydiId.HasValue && notIdler.Contains(g.NotKaydiId.Value)).ToListAsync();
                foreach (var bg in bagliGorevler) bg.NotKaydiId = null;
            }
            foreach (var n in notlar)
            {
                FizikselDosyaSil(n.KapakResmiYolu);
                foreach (var g in n.Gorseller) FizikselDosyaSil(g.DosyaYolu);
            }
            _context.Notlar.RemoveRange(notlar);

            var gorevler = await _context.Gorevler
                .Where(g => g.KullaniciId == kullaniciId && g.Durum == 0).ToListAsync();
            var gorevIdler = gorevler.Select(g => g.Id).ToList();
            if (gorevIdler.Count > 0)
            {
                var odakBagli = await _context.OdakOturumlari
                    .Where(o => o.GorevId.HasValue && gorevIdler.Contains(o.GorevId.Value)).ToListAsync();
                foreach (var o in odakBagli) o.GorevId = null;
            }
            _context.Gorevler.RemoveRange(gorevler);

            var islemler = await _context.Harcamalar
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 0).ToListAsync();
            foreach (var h in islemler) FizikselDosyaSil(h.FisResmiYolu);
            _context.Harcamalar.RemoveRange(islemler);

            await _context.SaveChangesAsync();
            TempData["Mesaj"] = "Çöp kutusu boşaltıldı.";
            return RedirectToAction(nameof(Index));
        }

        private void FizikselDosyaSil(string? goreceliYol)
        {
            if (string.IsNullOrWhiteSpace(goreceliYol)) return;
            try
            {
                var temizYol = goreceliYol.TrimStart('/', '\\').Replace('/', Path.DirectorySeparatorChar);
                var tamYol = Path.Combine(_env.WebRootPath, temizYol);
                if (System.IO.File.Exists(tamYol))
                {
                    System.IO.File.Delete(tamYol);
                }
            }
            catch
            {
                // Dosya silinirken oluşabilecek I/O hataları işlemi kesmesin
            }
        }
    }
}
