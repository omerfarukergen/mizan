using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models.ViewModels;
using Mizan.Services;

namespace Mizan.Controllers
{
    public class CopKutusuController : MizanBaseController
    {
        private readonly MizanDbContext _context;
        private readonly IWebHostEnvironment _env;

        public CopKutusuController(MizanDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var kullaniciId = AktifKullaniciId;

            var notlar = await _context.Notlar
                .Where(n => n.KullaniciId == kullaniciId && n.Durum == 0)
                .OrderByDescending(n => n.GuncellemeTarihi)
                .Select(n => new CopSatiri("not", n.Id, n.Baslik, n.Kategori!.KategoriAdi, n.GuncellemeTarihi, null))
                .ToListAsync();
            var gorevler = await _context.Gorevler
                .Where(g => g.KullaniciId == kullaniciId && g.Durum == 0)
                .OrderByDescending(g => g.Id)
                .Select(g => new CopSatiri("gorev", g.Id, g.Baslik, g.Kategori!.KategoriAdi, g.SonTarih, null))
                .ToListAsync();
            var islemler = await _context.Harcamalar
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 0)
                .OrderByDescending(h => h.Tarih)
                .Select(h => new CopSatiri("finans", h.Id, h.Baslik, h.Kategori!.KategoriAdi, h.Tarih, h.IslemTuru == "Gelir" ? h.Tutar : -h.Tutar))
                .ToListAsync();

            return View(new List<CopSatiri>([.. notlar, .. gorevler, .. islemler]));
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

            TempData["Mesaj"] = "Geri yüklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KaliciSil(string tur, int id)
        {
            await SilAsync(tur ?? "", id); // türü belli olmayan istek hiçbir şeyi silmesin
            TempData["Mesaj"] = "Kalıcı olarak silindi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Bosalt()
        {
            await SilAsync();
            TempData["Mesaj"] = "Çöp kutusu boşaltıldı.";
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Çöp kutusundaki tek kaydı ya da hepsini, bağları çözerek ve dosyalarıyla birlikte siler.</summary>
        private async Task SilAsync(string? tur = null, int? id = null)
        {
            var kullaniciId = AktifKullaniciId;
            var dosyalar = new List<string?>();

            if (tur is null or "not")
            {
                var notlar = await _context.Notlar.Include(n => n.Gorseller)
                    .Where(n => n.KullaniciId == kullaniciId && n.Durum == 0 && (id == null || n.Id == id)).ToListAsync();
                var idler = notlar.Select(n => (int?)n.Id).ToList();
                foreach (var g in await _context.Gorevler.Where(g => idler.Contains(g.NotKaydiId)).ToListAsync()) g.NotKaydiId = null;
                dosyalar.AddRange(notlar.SelectMany(n => n.Gorseller.Select(g => g.DosyaYolu).Append(n.KapakResmiYolu)));
                _context.Notlar.RemoveRange(notlar);
            }

            if (tur is null or "gorev")
            {
                var gorevler = await _context.Gorevler
                    .Where(g => g.KullaniciId == kullaniciId && g.Durum == 0 && (id == null || g.Id == id)).ToListAsync();
                var idler = gorevler.Select(g => (int?)g.Id).ToList();
                foreach (var o in await _context.OdakOturumlari.Where(o => idler.Contains(o.GorevId)).ToListAsync()) o.GorevId = null;
                _context.Gorevler.RemoveRange(gorevler);
            }

            if (tur is null or "finans")
            {
                var islemler = await _context.Harcamalar
                    .Where(h => h.KullaniciId == kullaniciId && h.Durum == 0 && (id == null || h.Id == id)).ToListAsync();
                dosyalar.AddRange(islemler.Select(h => h.FisResmiYolu));
                _context.Harcamalar.RemoveRange(islemler);
            }

            await _context.SaveChangesAsync();
            // Dosyalar ancak kayıtlar gerçekten silindikten sonra gider
            foreach (var yol in dosyalar) DosyaDogrulamaHelper.GuvenliGorselSil(_env.WebRootPath, yol);
        }
    }
}
