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
    public class GorevController : MizanBaseController
    {
        private readonly MizanDbContext _context;

        public GorevController(MizanDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? gorunum,
            string? arama,
            int? kategoriId,
            string? oncelik,
            string? durumFiltre,
            int sayfa = 1)
        {
            const int pageSize = 8;
            if (sayfa < 1) sayfa = 1;

            var aktifGorunum = gorunum == "matris" ? "matris" : "liste";
            var kullaniciId = AktifKullaniciId;
            var sorgu = _context.Gorevler
                .AsNoTracking()
                .Include(g => g.Kategori)
                .Include(g => g.NotKaydi)
                .Include(g => g.AltGorevler)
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

            if (aktifGorunum == "matris")
            {
                var aktifGorevler = await _context.Gorevler
                    .AsNoTracking()
                    .Include(g => g.Kategori)
                    .Include(g => g.AltGorevler)
                    .Where(g => g.KullaniciId == kullaniciId && g.Durum == 1 && !g.TamamlandiMi)
                    .OrderBy(g => g.SonTarih ?? DateTime.MaxValue)
                    .ToListAsync();

                var bugun = DateTime.Today;
                var yakinSinir = bugun.AddDays(2);
                var matris = new EisenhowerMatrisViewModel();

                foreach (var g in aktifGorevler)
                {
                    bool acil = g.SonTarih.HasValue && g.SonTarih.Value.Date <= bugun;
                    bool yakin = g.SonTarih.HasValue && g.SonTarih.Value.Date <= yakinSinir;

                    if (g.Oncelik == "Yuksek" && (acil || yakin || !g.SonTarih.HasValue) || (acil && g.Oncelik != "Dusuk"))
                    {
                        matris.HemenYap.Add(g);
                    }
                    else if (g.Oncelik == "Yuksek" || g.Oncelik == "Orta")
                    {
                        matris.Planla.Add(g);
                    }
                    else if (yakin)
                    {
                        matris.HizlicaHallet.Add(g);
                    }
                    else
                    {
                        matris.Ertele.Add(g);
                    }
                }

                ViewBag.Matris = matris;
            }

            ViewBag.Gorunum = aktifGorunum;
            ViewBag.Arama = arama;
            ViewBag.KategoriId = kategoriId;
            ViewBag.Oncelik = oncelik;
            ViewBag.DurumFiltre = durumFiltre;
            await KategorileriYukleAsync(kategoriId);

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Olustur(int? notKaydiId)
        {
            await KategorileriYukleAsync();
            await NotlariYukleAsync(notKaydiId);
            return View(new Gorev { SonTarih = DateTime.Today, Oncelik = "Orta", NotKaydiId = notKaydiId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Olustur(
            [Bind("Baslik,Aciklama,SonTarih,HatirlatmaZamani,Oncelik,KategoriId,NotKaydiId")] Gorev model)
        {
            ModelState.Remove(nameof(model.Kullanici));
            ModelState.Remove(nameof(model.Kategori));
            ModelState.Remove(nameof(model.NotKaydi));
            ModelState.Remove(nameof(model.AltGorevler));

            if (!ModelState.IsValid)
            {
                await KategorileriYukleAsync(model.KategoriId);
                await NotlariYukleAsync(model.NotKaydiId);
                return View(model);
            }

            model.Baslik = model.Baslik.Trim();
            model.KategoriId = await _context.KullanilabilirKategoriIdAsync(AktifKullaniciId, model.KategoriId);
            model.NotKaydiId = await _context.KullaniciNotIdAsync(AktifKullaniciId, model.NotKaydiId);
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
                .Include(g => g.AltGorevler.OrderBy(a => a.Sira).ThenBy(a => a.Id))
                .FirstOrDefaultAsync(g => g.Id == id && g.KullaniciId == AktifKullaniciId && g.Durum == 1);

            if (gorev == null) return NotFound();

            await KategorileriYukleAsync(gorev.KategoriId);
            await NotlariYukleAsync(gorev.NotKaydiId);
            return View(gorev);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(
            int id,
            [Bind("Id,Baslik,Aciklama,SonTarih,HatirlatmaZamani,Oncelik,KategoriId,NotKaydiId,TamamlandiMi")] Gorev model)
        {
            if (id != model.Id) return BadRequest();

            ModelState.Remove(nameof(model.Kullanici));
            ModelState.Remove(nameof(model.Kategori));
            ModelState.Remove(nameof(model.NotKaydi));
            ModelState.Remove(nameof(model.AltGorevler));

            var mevcut = await _context.Gorevler
                .Include(g => g.AltGorevler)
                .FirstOrDefaultAsync(g => g.Id == id && g.KullaniciId == AktifKullaniciId && g.Durum == 1);

            if (mevcut == null) return NotFound();

            if (!ModelState.IsValid)
            {
                model.AltGorevler = mevcut.AltGorevler;
                await KategorileriYukleAsync(model.KategoriId);
                await NotlariYukleAsync(model.NotKaydiId);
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
            mevcut.KategoriId = await _context.KullanilabilirKategoriIdAsync(AktifKullaniciId, model.KategoriId);
            mevcut.NotKaydiId = await _context.KullaniciNotIdAsync(AktifKullaniciId, model.NotKaydiId);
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
                TempData["Mesaj"] = "Görev çöp kutusuna taşındı.";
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
                return Json(new { success = false, message = "Görev bulunamadı." });

            gorev.TamamlandiMi = !gorev.TamamlandiMi;
            await _context.SaveChangesAsync();

            var bekleyenSayisi = await _context.Gorevler
                .AsNoTracking()
                .CountAsync(g => g.KullaniciId == kullaniciId && g.Durum == 1 && !g.TamamlandiMi);

            return Json(new { success = true, tamamlandiMi = gorev.TamamlandiMi, bekleyenSayisi });
        }

        // ==================== ALT GÖREVLER (SUBTASKS) ====================

        [HttpPost]
        public async Task<JsonResult> AltGorevEkle([FromBody] AltGorevEkleRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Baslik))
                return Json(new { success = false, message = "Alt görev başlığı zorunludur." });

            var gorev = await _context.Gorevler
                .Include(g => g.AltGorevler)
                .FirstOrDefaultAsync(g => g.Id == request.GorevId && g.KullaniciId == AktifKullaniciId && g.Durum == 1);

            if (gorev == null)
                return Json(new { success = false, message = "Görev bulunamadı." });

            var alt = new AltGorev
            {
                Baslik = request.Baslik.Trim(),
                TamamlandiMi = false,
                Sira = gorev.AltGorevler.Count + 1,
                GorevId = gorev.Id
            };

            _context.AltGorevler.Add(alt);
            await _context.SaveChangesAsync();

            var toplam = gorev.AltGorevler.Count + 1;
            var tamamlanan = gorev.AltGorevler.Count(a => a.TamamlandiMi);

            return Json(new { success = true, id = alt.Id, baslik = alt.Baslik, tamamlanan, toplam });
        }

        [HttpPost]
        public async Task<JsonResult> AltGorevToggle(int id)
        {
            var alt = await _context.AltGorevler
                .Include(a => a.Gorev)
                .ThenInclude(g => g!.AltGorevler)
                .FirstOrDefaultAsync(a => a.Id == id && a.Gorev != null && a.Gorev.KullaniciId == AktifKullaniciId);

            if (alt == null)
                return Json(new { success = false });

            alt.TamamlandiMi = !alt.TamamlandiMi;
            await _context.SaveChangesAsync();

            var toplam = alt.Gorev!.AltGorevler.Count;
            var tamamlanan = alt.Gorev.AltGorevler.Count(a => a.TamamlandiMi);

            return Json(new { success = true, tamamlandiMi = alt.TamamlandiMi, gorevId = alt.GorevId, tamamlanan, toplam });
        }

        [HttpPost]
        public async Task<JsonResult> AltGorevSil(int id)
        {
            var alt = await _context.AltGorevler
                .Include(a => a.Gorev)
                .ThenInclude(g => g!.AltGorevler)
                .FirstOrDefaultAsync(a => a.Id == id && a.Gorev != null && a.Gorev.KullaniciId == AktifKullaniciId);

            if (alt == null)
                return Json(new { success = false });

            var gorev = alt.Gorev!;
            _context.AltGorevler.Remove(alt);
            await _context.SaveChangesAsync();

            var kalan = gorev.AltGorevler.Where(a => a.Id != id).ToList();
            return Json(new { success = true, gorevId = gorev.Id, tamamlanan = kalan.Count(a => a.TamamlandiMi), toplam = kalan.Count });
        }

        private async Task KategorileriYukleAsync(int? seciliId = null)
        {
            var kullaniciId = AktifKullaniciId;
            var kategoriler = await _context.Kategoriler
                .AsNoTracking()
                .Where(k => k.Tur == "Gorev" && k.Durum == 1 && (k.KullaniciId == null || k.KullaniciId == kullaniciId))
                .OrderBy(k => k.KategoriAdi)
                .ToListAsync();

            ViewBag.Kategoriler = new SelectList(kategoriler, "Id", "KategoriAdi", seciliId);
        }

        private async Task NotlariYukleAsync(int? seciliId = null)
        {
            var notlar = await _context.Notlar
                .AsNoTracking()
                .Where(n => n.KullaniciId == AktifKullaniciId && n.Durum == 1)
                .OrderByDescending(n => n.GuncellemeTarihi)
                .ToListAsync();

            ViewBag.Notlar = new SelectList(notlar, "Id", "Baslik", seciliId);
        }
    }

    public class AltGorevEkleRequest
    {
        public int GorevId { get; set; }
        public string Baslik { get; set; } = string.Empty;
    }
}
