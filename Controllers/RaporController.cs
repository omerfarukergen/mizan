using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models.ViewModels;

namespace Mizan.Controllers
{
    public class RaporController : MizanBaseController
    {
        private readonly MizanDbContext _context;

        public RaporController(MizanDbContext context)
        {
            _context = context;
        }

        /// <summary>Haftalık özet: bugün dahil son yedi gün.</summary>
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var bugun = DateTime.Today;
            var ilkGun = bugun.AddDays(-6);
            var onceki = ilkGun.AddDays(-7);
            var bitis = bugun.AddDays(1);

            var odaklar = _context.OdakOturumlari.AsNoTracking().Where(o => o.KullaniciId == AktifKullaniciId);
            var giderler = _context.Harcamalar.AsNoTracking().Where(h => h.KullaniciId == AktifKullaniciId && h.Durum == 1 && h.IslemTuru != "Gelir");

            var oturumlar = await odaklar
                .Where(o => o.BaslangicZamani >= onceki && o.BaslangicZamani < bitis)
                .Select(o => new { o.BaslangicZamani, o.SureDakika, o.GorevId, Is = o.Gorev != null ? o.Gorev.Baslik : null })
                .ToListAsync();
            var buHafta = oturumlar.Where(o => o.BaslangicZamani >= ilkGun).ToList();

            var harcamalar = await giderler
                .Include(h => h.Kategori)
                .Where(h => h.Tarih >= ilkGun && h.Tarih < bitis)
                .ToListAsync();

            var isler = await _context.Gorevler.AsNoTracking()
                .Include(g => g.AltGorevler)
                .Include(g => g.Kategori)
                .Where(g => g.KullaniciId == AktifKullaniciId && g.Durum == 1 && g.SonTarih >= ilkGun && g.SonTarih < bitis)
                .OrderBy(g => g.SonTarih).ThenBy(g => g.Id)
                .ToListAsync();

            var aliskanliklar = await _context.Aliskanliklar
                .Where(a => a.KullaniciId == AktifKullaniciId && a.Durum == 1)
                .OrderBy(a => a.Id)
                .Select(a => new { a.Ad, Gunler = a.Kayitlar.Where(k => k.TamamlandiMi && k.Tarih >= ilkGun && k.Tarih < bitis).Select(k => k.Tarih).ToList() })
                .ToListAsync();

            var gunlukGider = await giderler
                .GroupBy(h => h.Tarih.Date)
                .Select(g => new { Gun = g.Key, Tutar = g.Sum(h => h.Tutar) })
                .ToListAsync();

            var gunler = Enumerable.Range(0, 7).Select(i => ilkGun.AddDays(i)).ToList();

            return View(new HaftalikOzetViewModel
            {
                Bugun = bugun,
                Odak = gunler.Select(g => new GunOdagi(g, buHafta.Where(o => o.BaslangicZamani.Date == g).Sum(o => o.SureDakika))).ToList(),
                OncekiOdak = oturumlar.Sum(o => o.SureDakika) - buHafta.Sum(o => o.SureDakika),
                OturumSayisi = buHafta.Count,
                EnUzunOturum = buHafta.Select(o => o.SureDakika).DefaultIfEmpty().Max(),
                OdakIsleri = buHafta
                    .GroupBy(o => o.GorevId)
                    .Select(g => new IsOdagi(g.First().Is ?? "Serbest odak", g.Sum(o => o.SureDakika), g.Count()))
                    .OrderByDescending(o => o.Dakika)
                    .Take(5)
                    .ToList(),
                Kategoriler = harcamalar
                    .GroupBy(h => h.KategoriId)
                    .Select(g => new HaftaKategorisi(g.First().Kategori, g.Sum(h => h.Tutar)))
                    .OrderByDescending(k => k.Tutar)
                    .ToList(),
                OncekiHarcama = gunlukGider.Where(g => g.Gun >= onceki && g.Gun < ilkGun).Sum(g => g.Tutar),
                IsSayisi = isler.Count,
                AcikIsler = isler.Where(g => !g.TamamlandiMi).ToList(),
                Aliskanliklar = aliskanliklar.Select(a => new AliskanlikHaftasi(a.Ad, gunler.Select(g => a.Gunler.Any(t => t.Date == g)).ToList())).ToList(),
                OdakSaati = await odaklar
                    .GroupBy(o => o.BaslangicZamani.Hour / 3)
                    .OrderByDescending(g => g.Sum(o => o.SureDakika))
                    .Select(g => (int?)g.Key * 3)
                    .FirstOrDefaultAsync(),
                HarcamaGunu = gunlukGider
                    .GroupBy(g => g.Gun.DayOfWeek)
                    .OrderByDescending(g => g.Sum(x => x.Tutar))
                    .Select(g => (DayOfWeek?)g.Key)
                    .FirstOrDefault(),
                GunSonuModu = await _context.GunSonuOzetleri
                    .Where(g => g.KullaniciId == AktifKullaniciId)
                    .GroupBy(g => g.Mod)
                    .OrderByDescending(g => g.Count())
                    .Select(g => g.Key)
                    .FirstOrDefaultAsync()
            });
        }
    }
}
