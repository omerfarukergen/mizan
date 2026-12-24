using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models;
using Mizan.Models.ViewModels;
using Mizan.Services;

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
            arama = string.IsNullOrWhiteSpace(arama) ? null : arama.Trim();
            var notlar = _context.Notlar.AsNoTracking().Where(n => n.KullaniciId == kullaniciId && n.Durum == 1);

            var sayilar = await notlar
                .GroupBy(n => n.KategoriId)
                .Select(g => new { KategoriId = g.Key, Sayi = g.Count(), Sabit = g.Count(n => n.SabitlendiMi) })
                .ToListAsync();

            var secilenler = notlar;
            if (arama != null) secilenler = secilenler.Where(n => n.Baslik.Contains(arama) || (n.Icerik != null && n.Icerik.Contains(arama)));
            if (kategoriId != null) secilenler = secilenler.Where(n => n.KategoriId == kategoriId);
            if (sadeceSabit) secilenler = secilenler.Where(n => n.SabitlendiMi);

            return View(new NotlarViewModel
            {
                Notlar = await secilenler
                    .OrderByDescending(n => n.SabitlendiMi)
                    .ThenByDescending(n => n.GuncellemeTarihi)
                    .Select(n => new NotSatiri(
                        n.Id,
                        n.Baslik,
                        n.Icerik != null && n.Icerik.Length > 300 ? n.Icerik.Substring(0, 300) : n.Icerik,
                        n.GuncellemeTarihi,
                        n.SabitlendiMi,
                        n.Kategori!.KategoriAdi,
                        n.Kategori.Renk,
                        n.KapakResmiYolu))
                    .ToListAsync(),
                Kategoriler = (await KategorilerAsync())
                    .Select(k => (k, sayilar.FirstOrDefault(s => s.KategoriId == k.Id)?.Sayi ?? 0))
                    .ToList(),
                ToplamSayi = sayilar.Sum(s => s.Sayi),
                SabitSayisi = sayilar.Sum(s => s.Sabit),
                Arama = arama,
                KategoriId = kategoriId,
                SadeceSabit = sadeceSabit
            });
        }

        [HttpGet]
        public Task<IActionResult> Olustur(int? kategoriId) => FormAsync(new NotKaydi { KategoriId = kategoriId });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Olustur(
            [Bind("Baslik,Icerik,KategoriId,SabitlendiMi")] NotKaydi model,
            IFormFile? kapakResmi,
            List<IFormFile>? ekGorseller)
        {
            var (kapak, ekler) = await GorselleriKaydetAsync(kapakResmi, ekGorseller);
            if (!ModelState.IsValid)
            {
                GorselleriSil([kapak, .. ekler]);
                return await FormAsync(model);
            }

            model.Baslik = TekSatir(model.Baslik);
            model.KategoriId = await _context.KullanilabilirKategoriIdAsync(AktifKullaniciId, model.KategoriId);
            model.KapakResmiYolu = kapak;
            model.KullaniciId = AktifKullaniciId;
            foreach (var yol in ekler) model.Gorseller.Add(new NotGorsel { DosyaYolu = yol });

            _context.Notlar.Add(model);
            await _context.SaveChangesAsync();

            TempData["Mesaj"] = "Not eklendi.";
            return RedirectToAction(nameof(Duzenle), new { id = model.Id });
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var notKaydi = await NotumAsync(id);
            return notKaydi == null ? NotFound() : await FormAsync(notKaydi);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(
            int id,
            [Bind("Id,Baslik,Icerik,KategoriId,SabitlendiMi")] NotKaydi model,
            IFormFile? kapakResmi,
            List<IFormFile>? ekGorseller)
        {
            if (id != model.Id) return BadRequest();

            var mevcut = await NotumAsync(id);
            if (mevcut == null) return NotFound();

            var (kapak, ekler) = await GorselleriKaydetAsync(kapakResmi, ekGorseller);
            if (!ModelState.IsValid)
            {
                GorselleriSil([kapak, .. ekler]);
                model.KapakResmiYolu = mevcut.KapakResmiYolu;
                model.Gorseller = mevcut.Gorseller;
                return await FormAsync(model);
            }

            var eskiKapak = kapak == null ? null : mevcut.KapakResmiYolu;
            mevcut.KapakResmiYolu = kapak ?? mevcut.KapakResmiYolu;
            foreach (var yol in ekler) mevcut.Gorseller.Add(new NotGorsel { DosyaYolu = yol });

            await YazAsync(mevcut, model.Baslik, model.Icerik, model.KategoriId, model.SabitlendiMi);
            GorselleriSil(eskiKapak);

            TempData["Mesaj"] = "Not kaydedildi.";
            return RedirectToAction(nameof(Duzenle), new { id });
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

            // Sabitlemek notu değiştirmez; tarihi aynı kalır
            notKaydi.SabitlendiMi = !notKaydi.SabitlendiMi;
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
                sb.AppendLine($"> Kategori: {notKaydi.Kategori.KategoriAdi}, güncelleme: {notKaydi.GuncellemeTarihi:dd.MM.yyyy HH:mm}");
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
                TempData["Mesaj"] = "Not çöp kutusuna taşındı.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<JsonResult> OtomatikKaydet([FromBody] NotOtomatikKaydetRequest request)
        {
            if (request == null || request.Id <= 0 || string.IsNullOrWhiteSpace(request.Baslik))
                return AjaxHata("Başlık boş olamaz.");

            var mevcut = await NotumAsync(request.Id);
            if (mevcut == null)
                return AjaxHata("Not bulunamadı.");

            await YazAsync(mevcut, request.Baslik, request.Icerik, request.KategoriId, request.SabitlendiMi);

            return Json(new
            {
                success = true,
                saat = mevcut.GuncellemeTarihi.ToString("HH:mm")
            });
        }

        private Task<NotKaydi?> NotumAsync(int id) => _context.Notlar
            .Include(n => n.Gorseller)
            .FirstOrDefaultAsync(n => n.Id == id && n.KullaniciId == AktifKullaniciId && n.Durum == 1);

        private async Task YazAsync(NotKaydi notKaydi, string baslik, string? icerik, int? kategoriId, bool sabit)
        {
            baslik = TekSatir(baslik);
            notKaydi.Baslik = baslik.Length > 200 ? baslik[..200] : baslik;
            notKaydi.Icerik = icerik;
            notKaydi.KategoriId = await _context.KullanilabilirKategoriIdAsync(AktifKullaniciId, kategoriId);
            notKaydi.SabitlendiMi = sabit;
            notKaydi.GuncellemeTarihi = DateTime.Now;
            await _context.SaveChangesAsync();
        }

        private static string TekSatir(string metin) =>
            string.Join(' ', metin.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

        private async Task<IActionResult> FormAsync(NotKaydi notKaydi)
        {
            ViewBag.Kategoriler = new SelectList(await KategorilerAsync(), "Id", "KategoriAdi", notKaydi.KategoriId);
            if (notKaydi.Id != 0)
            {
                ViewBag.BagliGorevler = await _context.Gorevler
                    .AsNoTracking()
                    .Include(g => g.Kategori)
                    .Include(g => g.AltGorevler)
                    .Where(g => g.KullaniciId == AktifKullaniciId && g.Durum == 1 && g.NotKaydiId == notKaydi.Id)
                    .OrderBy(g => g.TamamlandiMi)
                    .ThenBy(g => g.SonTarih ?? DateTime.MaxValue)
                    .ToListAsync();
            }
            return View(notKaydi);
        }

        private Task<List<Kategori>> KategorilerAsync()
        {
            var kullaniciId = AktifKullaniciId;
            return _context.Kategoriler
                .AsNoTracking()
                .Where(k => k.Tur == "Not" && k.Durum == 1 && (k.KullaniciId == null || k.KullaniciId == kullaniciId))
                .OrderBy(k => k.KategoriAdi)
                .ToListAsync();
        }

        private void GorselleriSil(params IEnumerable<string?> yollar)
        {
            foreach (var yol in yollar) DosyaDogrulamaHelper.GuvenliGorselSil(_env.WebRootPath, yol);
        }

        /// <summary>Hatalı dosyayı ModelState'e yazar; kaydedilenlerin yollarını döner.</summary>
        private async Task<(string? Kapak, List<string> Ekler)> GorselleriKaydetAsync(IFormFile? kapakResmi, List<IFormFile>? ekGorseller)
        {
            async Task<string?> KaydetAsync(IFormFile dosya, string alan)
            {
                var (basarili, yolVeyaHata) = await DosyaDogrulamaHelper.GuvenliGorselKaydetAsync(
                    dosya, _env.WebRootPath, "NotImages", MaxDosyaBoyutu, gifIzinli: true);
                if (basarili) return yolVeyaHata;
                ModelState.AddModelError(alan, yolVeyaHata);
                return null;
            }

            var kapak = kapakResmi is { Length: > 0 } ? await KaydetAsync(kapakResmi, nameof(kapakResmi)) : null;
            var ekler = new List<string>();
            foreach (var dosya in (ekGorseller ?? []).Where(f => f.Length > 0))
            {
                if (await KaydetAsync(dosya, nameof(ekGorseller)) is not { } yol) break;
                ekler.Add(yol);
            }
            return (kapak, ekler);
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
