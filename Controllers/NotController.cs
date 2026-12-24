using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models;

namespace Mizan.Controllers
{
    public class NotController : MizanBaseController
    {
        private readonly MizanDbContext _context;
        private readonly IWebHostEnvironment _env;

        private const long MaxDosyaBoyutu = 5 * 1024 * 1024; // 5 MB

        public NotController(MizanDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? arama, int? kategoriId, bool sadeceSabit = false)
        {
            var kullaniciId = AktifKullaniciId;
            var sorgu = _context.Notlar
                .AsNoTracking()
                .Include(n => n.Kategori)
                .Include(n => n.Gorseller)
                .Where(n => n.KullaniciId == kullaniciId && n.Durum == 1);

            if (!string.IsNullOrWhiteSpace(arama))
            {
                var q = arama.Trim();
                sorgu = sorgu.Where(n => n.Baslik.Contains(q) || (n.Icerik != null && n.Icerik.Contains(q)));
            }

            if (kategoriId.HasValue)
            {
                sorgu = sorgu.Where(n => n.KategoriId == kategoriId.Value);
            }

            if (sadeceSabit)
            {
                sorgu = sorgu.Where(n => n.SabitlendiMi);
            }

            var notlar = await sorgu
                .OrderByDescending(n => n.SabitlendiMi)
                .ThenByDescending(n => n.GuncellemeTarihi)
                .ToListAsync();

            ViewBag.Arama = arama;
            ViewBag.KategoriId = kategoriId;
            ViewBag.SadeceSabit = sadeceSabit;
            await KategorileriYukleAsync(kategoriId);

            return View(notlar);
        }

        [HttpGet]
        public async Task<IActionResult> Olustur()
        {
            await KategorileriYukleAsync();
            return View(new NotKaydi());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Olustur(
            [Bind("Baslik,Icerik,KategoriId,SabitlendiMi")] NotKaydi model,
            IFormFile? kapakResmi,
            List<IFormFile>? ekGorseller)
        {
            ModelState.Remove(nameof(model.Kullanici));
            ModelState.Remove(nameof(model.Kategori));
            ModelState.Remove(nameof(model.Gorseller));

            if (kapakResmi != null && kapakResmi.Length > 0)
            {
                var (basarili, yolVeyaHata) = await NotGorseliKaydetAsync(kapakResmi);
                if (!basarili)
                    ModelState.AddModelError("kapakResmi", yolVeyaHata);
                else
                    model.KapakResmiYolu = yolVeyaHata;
            }

            var yuklenenEkler = new List<string>();
            if (ekGorseller != null && ekGorseller.Count > 0)
            {
                foreach (var dosya in ekGorseller.Where(f => f.Length > 0))
                {
                    var (basarili, yolVeyaHata) = await NotGorseliKaydetAsync(dosya);
                    if (!basarili)
                    {
                        ModelState.AddModelError("ekGorseller", yolVeyaHata);
                        break;
                    }
                    yuklenenEkler.Add(yolVeyaHata);
                }
            }

            if (!ModelState.IsValid)
            {
                GorselleriSil([model.KapakResmiYolu, .. yuklenenEkler]);
                model.KapakResmiYolu = null;
                await KategorileriYukleAsync(model.KategoriId);
                return View(model);
            }

            model.Baslik = model.Baslik.Trim();
            model.KategoriId = await _context.KullanilabilirKategoriIdAsync(AktifKullaniciId, model.KategoriId);
            model.KullaniciId = AktifKullaniciId;
            model.OlusturmaTarihi = DateTime.Now;
            model.GuncellemeTarihi = DateTime.Now;
            model.Durum = 1;

            foreach (var yol in yuklenenEkler)
            {
                model.Gorseller.Add(new NotGorsel
                {
                    DosyaYolu = yol,
                    YuklenmeTarihi = DateTime.Now
                });
            }

            _context.Notlar.Add(model);
            await _context.SaveChangesAsync();

            TempData["Mesaj"] = "Not oluşturuldu.";
            return RedirectToAction(nameof(Duzenle), new { id = model.Id });
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var notKaydi = await _context.Notlar
                .Include(n => n.Gorseller)
                .FirstOrDefaultAsync(n => n.Id == id && n.KullaniciId == AktifKullaniciId && n.Durum == 1);

            if (notKaydi == null)
            {
                return NotFound();
            }

            ViewBag.BagliGorevler = await _context.Gorevler
                .AsNoTracking()
                .Where(g => g.KullaniciId == AktifKullaniciId && g.Durum == 1 && g.NotKaydiId == id)
                .OrderBy(g => g.TamamlandiMi)
                .ThenBy(g => g.SonTarih ?? DateTime.MaxValue)
                .ToListAsync();

            await KategorileriYukleAsync(notKaydi.KategoriId);
            return View(notKaydi);
        }

        [HttpPost]
        public async Task<JsonResult> NotaGorevEkle([FromBody] NotaGorevRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Baslik))
                return Json(new { success = false, message = "Görev başlığı zorunludur." });

            var kullaniciId = AktifKullaniciId;
            var notVar = await _context.Notlar.AnyAsync(n => n.Id == request.NotKaydiId && n.KullaniciId == kullaniciId && n.Durum == 1);
            if (!notVar) return Json(new { success = false, message = "Not bulunamadı." });

            var gorev = new Gorev
            {
                Baslik = request.Baslik.Trim(),
                SonTarih = DateTime.Today,
                Oncelik = "Orta",
                TamamlandiMi = false,
                Durum = 1,
                NotKaydiId = request.NotKaydiId,
                KullaniciId = kullaniciId
            };

            _context.Gorevler.Add(gorev);
            await _context.SaveChangesAsync();

            return Json(new { success = true, id = gorev.Id, baslik = gorev.Baslik });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(
            int id,
            [Bind("Id,Baslik,Icerik,KategoriId,SabitlendiMi")] NotKaydi model,
            IFormFile? kapakResmi,
            List<IFormFile>? ekGorseller)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            ModelState.Remove(nameof(model.Kullanici));
            ModelState.Remove(nameof(model.Kategori));
            ModelState.Remove(nameof(model.Gorseller));

            var mevcut = await _context.Notlar
                .Include(n => n.Gorseller)
                .FirstOrDefaultAsync(n => n.Id == id && n.KullaniciId == AktifKullaniciId && n.Durum == 1);

            if (mevcut == null)
            {
                return NotFound();
            }

            string? yeniKapak = null;
            if (kapakResmi != null && kapakResmi.Length > 0)
            {
                var (basarili, yolVeyaHata) = await NotGorseliKaydetAsync(kapakResmi);
                if (!basarili)
                    ModelState.AddModelError("kapakResmi", yolVeyaHata);
                else
                    yeniKapak = yolVeyaHata;
            }

            var yeniEkler = new List<string>();
            foreach (var dosya in (ekGorseller ?? []).Where(f => f.Length > 0))
            {
                var (basarili, yolVeyaHata) = await NotGorseliKaydetAsync(dosya);
                if (!basarili)
                {
                    ModelState.AddModelError("ekGorseller", yolVeyaHata);
                    break;
                }
                yeniEkler.Add(yolVeyaHata);
            }

            if (!ModelState.IsValid)
            {
                GorselleriSil([yeniKapak, .. yeniEkler]);
                model.KapakResmiYolu = mevcut.KapakResmiYolu;
                model.Gorseller = mevcut.Gorseller;
                await KategorileriYukleAsync(model.KategoriId);
                return View(model);
            }

            var eskiKapak = yeniKapak == null ? null : mevcut.KapakResmiYolu;
            mevcut.KapakResmiYolu = yeniKapak ?? mevcut.KapakResmiYolu;
            foreach (var yol in yeniEkler)
            {
                mevcut.Gorseller.Add(new NotGorsel { NotKaydiId = mevcut.Id, DosyaYolu = yol, YuklenmeTarihi = DateTime.Now });
            }

            mevcut.Baslik = model.Baslik.Trim();
            mevcut.Icerik = model.Icerik;
            mevcut.KategoriId = await _context.KullanilabilirKategoriIdAsync(AktifKullaniciId, model.KategoriId);
            mevcut.SabitlendiMi = model.SabitlendiMi;
            mevcut.GuncellemeTarihi = DateTime.Now;

            await _context.SaveChangesAsync();
            GorselleriSil(eskiKapak);

            TempData["Mesaj"] = "Not kaydedildi.";
            return RedirectToAction(nameof(Duzenle), new { id = mevcut.Id });
        }

        [HttpPost]
        public async Task<JsonResult> KapakKaldir(int id)
        {
            var notKaydi = await _context.Notlar
                .FirstOrDefaultAsync(n => n.Id == id && n.KullaniciId == AktifKullaniciId && n.Durum == 1);

            if (notKaydi == null)
                return Json(new { success = false, message = "Not bulunamadı." });

            var eskiKapak = notKaydi.KapakResmiYolu;
            notKaydi.KapakResmiYolu = null;
            notKaydi.GuncellemeTarihi = DateTime.Now;
            await _context.SaveChangesAsync();
            GorselleriSil(eskiKapak);

            return Json(new { success = true });
        }

        [HttpPost]
        public async Task<JsonResult> GorselSil(int id)
        {
            var gorsel = await _context.NotGorselleri
                .Include(g => g.NotKaydi)
                .FirstOrDefaultAsync(g => g.Id == id && g.NotKaydi != null && g.NotKaydi.KullaniciId == AktifKullaniciId);

            if (gorsel == null)
                return Json(new { success = false, message = "Görsel bulunamadı." });

            _context.NotGorselleri.Remove(gorsel);
            await _context.SaveChangesAsync();
            GorselleriSil(gorsel.DosyaYolu);

            return Json(new { success = true });
        }

        [HttpPost]
        public async Task<JsonResult> SabitleDegistir(int id)
        {
            var notKaydi = await _context.Notlar
                .FirstOrDefaultAsync(n => n.Id == id && n.KullaniciId == AktifKullaniciId && n.Durum == 1);

            if (notKaydi == null)
            {
                return Json(new { success = false, message = "Not bulunamadı." });
            }

            notKaydi.SabitlendiMi = !notKaydi.SabitlendiMi;
            notKaydi.GuncellemeTarihi = DateTime.Now;
            await _context.SaveChangesAsync();

            return Json(new { success = true, sabitlendiMi = notKaydi.SabitlendiMi });
        }

        [HttpGet]
        public async Task<IActionResult> MarkdownIndir(int id)
        {
            var notKaydi = await _context.Notlar
                .AsNoTracking()
                .Include(n => n.Kategori)
                .FirstOrDefaultAsync(n => n.Id == id && n.KullaniciId == AktifKullaniciId && n.Durum == 1);

            if (notKaydi == null) return NotFound();

            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"# {notKaydi.Baslik}");
            sb.AppendLine();
            if (notKaydi.Kategori != null)
            {
                sb.AppendLine($"> Kategori: {notKaydi.Kategori.KategoriAdi} · Güncelleme: {notKaydi.GuncellemeTarihi:dd.MM.yyyy HH:mm}");
                sb.AppendLine();
            }
            sb.AppendLine(notKaydi.Icerik ?? string.Empty);

            var guvenliAd = string.Concat(notKaydi.Baslik.Select(c => char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '-'))
                .Trim('-');
            if (string.IsNullOrWhiteSpace(guvenliAd)) guvenliAd = $"not-{notKaydi.Id}";

            var bytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());
            return File(bytes, "text/markdown; charset=utf-8", $"{guvenliAd}.md");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var notKaydi = await _context.Notlar
                .FirstOrDefaultAsync(n => n.Id == id && n.KullaniciId == AktifKullaniciId && n.Durum == 1);

            if (notKaydi != null)
            {
                notKaydi.Durum = 0;
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Not arşivlendi.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<JsonResult> OtomatikKaydet([FromBody] NotOtomatikKaydetRequest request)
        {
            if (request == null || request.Id <= 0 || string.IsNullOrWhiteSpace(request.Baslik))
                return AjaxHata("Başlık boş olamaz.");

            var kullaniciId = AktifKullaniciId;
            var mevcut = await _context.Notlar
                .FirstOrDefaultAsync(n => n.Id == request.Id && n.KullaniciId == kullaniciId && n.Durum == 1);

            if (mevcut == null)
                return AjaxHata("Not bulunamadı.");

            int? gecerliKategoriId = null;
            if (request.KategoriId.HasValue)
            {
                var katVar = await _context.Kategoriler.AsNoTracking().AnyAsync(k =>
                    k.Id == request.KategoriId.Value && k.Tur == "Not" && k.Durum == 1 &&
                    (k.KullaniciId == null || k.KullaniciId == kullaniciId));
                if (katVar) gecerliKategoriId = request.KategoriId.Value;
            }

            mevcut.Baslik = request.Baslik.Trim();
            if (mevcut.Baslik.Length > 200) mevcut.Baslik = mevcut.Baslik[..200];
            mevcut.Icerik = request.Icerik;
            mevcut.KategoriId = gecerliKategoriId;
            mevcut.SabitlendiMi = request.SabitlendiMi;
            mevcut.GuncellemeTarihi = DateTime.Now;

            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                saat = mevcut.GuncellemeTarihi.ToString("HH:mm")
            });
        }

        private void GorselleriSil(params IEnumerable<string?> yollar)
        {
            foreach (var yol in yollar) Mizan.Services.DosyaDogrulamaHelper.GuvenliGorselSil(_env.WebRootPath, yol);
        }

        private Task<(bool Basarili, string YolVeyaHata)> NotGorseliKaydetAsync(IFormFile dosya)
        {
            return Mizan.Services.DosyaDogrulamaHelper.GuvenliGorselKaydetAsync(
                dosya,
                _env.WebRootPath,
                "NotImages",
                MaxDosyaBoyutu,
                gifIzinli: true);
        }

        private async Task KategorileriYukleAsync(int? seciliId = null)
        {
            var kullaniciId = AktifKullaniciId;
            var kategoriler = await _context.Kategoriler
                .AsNoTracking()
                .Where(k => k.Tur == "Not" && k.Durum == 1 && (k.KullaniciId == null || k.KullaniciId == kullaniciId))
                .OrderBy(k => k.KategoriAdi)
                .ToListAsync();

            ViewBag.Kategoriler = new SelectList(kategoriler, "Id", "KategoriAdi", seciliId);
        }
    }

    public class NotaGorevRequest
    {
        public int NotKaydiId { get; set; }
        public string Baslik { get; set; } = string.Empty;
    }

    public class NotOtomatikKaydetRequest
    {
        public int Id { get; set; }
        public string Baslik { get; set; } = string.Empty;
        public string? Icerik { get; set; }
        public int? KategoriId { get; set; }
        public bool SabitlendiMi { get; set; }
    }
}
