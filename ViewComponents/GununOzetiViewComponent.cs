using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models.ViewModels;

namespace Mizan.ViewComponents
{
    public class GununOzetiViewComponent : ViewComponent
    {
        private readonly MizanDbContext _context;

        public GununOzetiViewComponent(MizanDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var model = new GununOzetiViewModel();

            var userIdClaim = HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int kullaniciId))
            {
                return View(model);
            }

            var simdi = DateTime.Now;
            var ayBasi = new DateTime(simdi.Year, simdi.Month, 1);
            var sonrakiAyBasi = ayBasi.AddMonths(1);
            var bugunBasi = DateTime.Today;
            var yarinBasi = bugunBasi.AddDays(1);

            var kullanici = await _context.Kullanicilar
                .AsNoTracking()
                .Where(k => k.Id == kullaniciId)
                .Select(k => new { k.ParaBirimi })
                .FirstOrDefaultAsync();

            model.ParaBirimi = string.IsNullOrWhiteSpace(kullanici?.ParaBirimi) ? "₺" : kullanici!.ParaBirimi;

            model.BekleyenGorevSayisi = await _context.Gorevler
                .AsNoTracking()
                .CountAsync(g => g.KullaniciId == kullaniciId && g.Durum == 1 && !g.TamamlandiMi);

            var buAyIslemler = await _context.Harcamalar
                .AsNoTracking()
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1 && h.Tarih >= ayBasi && h.Tarih < sonrakiAyBasi)
                .Select(h => new { h.IslemTuru, h.Tutar })
                .ToListAsync();

            model.AylikGelir = buAyIslemler.Where(x => x.IslemTuru == "Gelir").Sum(x => x.Tutar);
            model.AylikGider = buAyIslemler.Where(x => x.IslemTuru != "Gelir").Sum(x => x.Tutar);

            model.BugunkuOdakDakika = await _context.OdakOturumlari
                .AsNoTracking()
                .Where(o => o.KullaniciId == kullaniciId && o.BaslangicZamani >= bugunBasi && o.BaslangicZamani < yarinBasi)
                .SumAsync(o => (int?)o.SureDakika) ?? 0;

            return View(model);
        }
    }
}
