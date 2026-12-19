using System.Globalization;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models;
using Mizan.Models.ViewModels;
using Mizan.Services;

namespace Mizan.Controllers
{
    [Authorize]
    public class HarcamaController : Controller
    {
        private readonly MizanDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly ITekrarEdenIslemService _tekrarService;

        private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        private const long MaxDosyaBoyutu = 5 * 1024 * 1024; // 5 MB

        public HarcamaController(
            MizanDbContext context,
            IWebHostEnvironment env,
            ITekrarEdenIslemService tekrarService)
        {
            _context = context;
            _env = env;
            _tekrarService = tekrarService;
        }

        private int AktifKullaniciId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        public async Task<IActionResult> Index(
            string? tab,
            string? islemTuru,
            string? arama,
            int? kategoriId,
            DateTime? baslangic,
            DateTime? bitis,
            int sayfa = 1)
        {
            const int pageSize = 8;
            if (sayfa < 1) sayfa = 1;

            var kullaniciId = AktifKullaniciId;
            var aktifSekme = tab is "tekrar" or "butce" ? tab : "islemler";

            // Günü gelen tekrar eden işlemleri otomatik işle (mükerrer korumalı)
            await _tekrarService.GünüGelenleriIsleAsync(kullaniciId);

            var simdi = DateTime.Now;
            var bugun = DateTime.Today;
            var ayBasi = new DateTime(simdi.Year, simdi.Month, 1);
            var sonrakiAyBasi = ayBasi.AddMonths(1);

            // Bu ay gelir / gider özeti
            var buAyKayitlar = await _context.Harcamalar
                .AsNoTracking()
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1 && h.Tarih >= ayBasi && h.Tarih < sonrakiAyBasi)
                .Select(h => new { h.IslemTuru, h.Tutar, h.KategoriId })
                .ToListAsync();

            var buAyGelir = buAyKayitlar.Where(x => x.IslemTuru == "Gelir").Sum(x => x.Tutar);
            var buAyGider = buAyKayitlar.Where(x => x.IslemTuru != "Gelir").Sum(x => x.Tutar);

            // 1. Sekme: İşlemler listesi + filtreler
            var sorgu = _context.Harcamalar
                .AsNoTracking()
                .Include(h => h.Kategori)
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1);

            if (!string.IsNullOrWhiteSpace(islemTuru) && islemTuru is "Gelir" or "Gider")
            {
                sorgu = sorgu.Where(h => h.IslemTuru == islemTuru);
            }

            if (!string.IsNullOrWhiteSpace(arama))
            {
                var q = arama.Trim();
                sorgu = sorgu.Where(h => h.Baslik.Contains(q));
            }

            if (kategoriId.HasValue)
            {
                sorgu = sorgu.Where(h => h.KategoriId == kategoriId.Value);
            }

            if (baslangic.HasValue)
            {
                sorgu = sorgu.Where(h => h.Tarih >= baslangic.Value.Date);
            }

            if (bitis.HasValue)
            {
                sorgu = sorgu.Where(h => h.Tarih <= bitis.Value.Date);
            }

            var filtrelenenToplam = await sorgu.SumAsync(h => h.IslemTuru == "Gelir" ? h.Tutar : -h.Tutar);
            var toplamKayit = await sorgu.CountAsync();

            var kayitlar = await sorgu
                .OrderByDescending(h => h.Tarih)
                .ThenByDescending(h => h.Id)
                .Skip((sayfa - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // 2. Sekme: Tekrar Eden İşlemler
            var tekrarEdenlerHam = await _context.TekrarEdenIslemler
                .AsNoTracking()
                .Include(t => t.Kategori)
                .Where(t => t.KullaniciId == kullaniciId && t.Durum == 1)
                .OrderByDescending(t => t.AktifMi)
                .ThenBy(t => t.IslemGunu)
                .ToListAsync();

            var tekrarEdenKartlar = tekrarEdenlerHam.Select(t =>
            {
                var sonraki = _tekrarService.SonrakiTarihiHesapla(t, bugun);
                return new TekrarEdenIslemKartDto
                {
                    Islem = t,
                    SonrakiTarih = sonraki,
                    KalanGun = Math.Max(0, (sonraki - bugun).Days)
                };
            }).OrderBy(x => !x.Islem.AktifMi).ThenBy(x => x.KalanGun).ToList();

            decimal sabitAylikGelir = tekrarEdenlerHam
                .Where(t => t.AktifMi && t.IslemTuru == "Gelir")
                .Sum(t => t.Periyot == "Haftalik" ? t.Tutar * 4m : t.Periyot == "Yillik" ? t.Tutar / 12m : t.Tutar);

            decimal sabitAylikGider = tekrarEdenlerHam
                .Where(t => t.AktifMi && t.IslemTuru != "Gelir")
                .Sum(t => t.Periyot == "Haftalik" ? t.Tutar * 4m : t.Periyot == "Yillik" ? t.Tutar / 12m : t.Tutar);

            // 3. Sekme: Bütçe Limitleri & Kumbara Hedefleri
            var giderKategorileri = await _context.Kategoriler
                .AsNoTracking()
                .Where(k => k.Tur == "Harcama" && k.Durum == 1)
                .OrderBy(k => k.KategoriAdi)
                .ToListAsync();

            var giderMap = buAyKayitlar
                .Where(x => x.IslemTuru != "Gelir" && x.KategoriId.HasValue)
                .GroupBy(x => x.KategoriId!.Value)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Tutar));

            var kategoriButceleri = giderKategorileri.Select(k => new KategoriButceDurumDto
            {
                KategoriId = k.Id,
                KategoriAdi = k.KategoriAdi,
                AylikLimit = k.AylikButceLimiti,
                BuAyHarcanan = giderMap.GetValueOrDefault(k.Id)
            }).ToList();

            var hedefler = await _context.FinansHedefleri
                .AsNoTracking()
                .Where(f => f.KullaniciId == kullaniciId && f.Durum == 1)
                .OrderBy(f => f.HedefTarih ?? DateTime.MaxValue)
                .ToListAsync();

            var tumFinansKategorileri = await _context.Kategoriler
                .AsNoTracking()
                .Where(k => (k.Tur == "Harcama" || k.Tur == "Gelir") && k.Durum == 1)
                .OrderBy(k => k.Tur)
                .ThenBy(k => k.KategoriAdi)
                .ToListAsync();

            var model = new FinansIndexViewModel
            {
                AktifSekme = aktifSekme,
                BuAyGelir = buAyGelir,
                BuAyGider = buAyGider,
                Islemler = new PagedListViewModel<Harcama>
                {
                    Items = kayitlar,
                    CurrentPage = sayfa,
                    PageSize = pageSize,
                    TotalCount = toplamKayit
                },
                FiltrelenenToplam = filtrelenenToplam,
                TekrarEdenler = tekrarEdenKartlar,
                SabitAylikGelir = sabitAylikGelir,
                SabitAylikGider = sabitAylikGider,
                TumFinansKategorileri = tumFinansKategorileri,
                KategoriButceleri = kategoriButceleri,
                Hedefler = hedefler
            };

            ViewBag.IslemTuru = islemTuru;
            ViewBag.Arama = arama;
            ViewBag.KategoriId = kategoriId;
            ViewBag.Baslangic = baslangic?.ToString("yyyy-MM-dd");
            ViewBag.Bitis = bitis?.ToString("yyyy-MM-dd");
            ViewBag.Kategoriler = new SelectList(tumFinansKategorileri, "Id", "KategoriAdi", kategoriId);

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> CsvIndir(
            string? islemTuru,
            string? arama,
            int? kategoriId,
            DateTime? baslangic,
            DateTime? bitis)
        {
            var kullaniciId = AktifKullaniciId;
            var sorgu = _context.Harcamalar
                .AsNoTracking()
                .Include(h => h.Kategori)
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1);

            if (!string.IsNullOrWhiteSpace(islemTuru) && islemTuru is "Gelir" or "Gider")
                sorgu = sorgu.Where(h => h.IslemTuru == islemTuru);

            if (!string.IsNullOrWhiteSpace(arama))
                sorgu = sorgu.Where(h => h.Baslik.Contains(arama.Trim()));

            if (kategoriId.HasValue)
                sorgu = sorgu.Where(h => h.KategoriId == kategoriId.Value);

            if (baslangic.HasValue)
                sorgu = sorgu.Where(h => h.Tarih >= baslangic.Value.Date);

            if (bitis.HasValue)
                sorgu = sorgu.Where(h => h.Tarih <= bitis.Value.Date);

            var liste = await sorgu.OrderByDescending(h => h.Tarih).ToListAsync();
            var tr = new CultureInfo("tr-TR");

            var sb = new StringBuilder();
            sb.AppendLine("Tarih;Tür;Başlık;Kategori;Tutar (TL)");

            foreach (var item in liste)
            {
                var baslik = item.Baslik.Replace(";", ",").Replace("\"", "'");
                var kat = (item.Kategori?.KategoriAdi ?? "Genel").Replace(";", ",");
                var tutar = item.Tutar.ToString("N2", tr);
                sb.AppendLine($"{item.Tarih:dd.MM.yyyy};{item.IslemTuru};{baslik};{kat};{tutar}");
            }

            // UTF-8 BOM ile Excel'de Türkçe karakter uyumluluğu
            var preamble = Encoding.UTF8.GetPreamble();
            var contentBytes = Encoding.UTF8.GetBytes(sb.ToString());
            var resultBytes = new byte[preamble.Length + contentBytes.Length];
            Buffer.BlockCopy(preamble, 0, resultBytes, 0, preamble.Length);
            Buffer.BlockCopy(contentBytes, 0, resultBytes, preamble.Length, contentBytes.Length);

            var dosyaAdi = $"mizan-finans-{DateTime.Today:yyyyMMdd}.csv";
            return File(resultBytes, "text/csv; charset=utf-8", dosyaAdi);
        }

        [HttpGet]
        public async Task<IActionResult> Olustur(string? islemTuru)
        {
            var tur = islemTuru == "Gelir" ? "Gelir" : "Gider";
            await FinansKategorileriniYukleAsync();
            return View(new Harcama { Tarih = DateTime.Today, IslemTuru = tur });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Olustur(Harcama model, IFormFile? fisResmi)
        {
            ModelState.Remove(nameof(model.Kullanici));
            ModelState.Remove(nameof(model.Kategori));
            ModelState.Remove(nameof(model.TekrarEdenIslem));

            if (fisResmi != null && fisResmi.Length > 0)
            {
                var (basarili, yolVeyaHata) = await FisGorseliKaydetAsync(fisResmi);
                if (!basarili) ModelState.AddModelError("fisResmi", yolVeyaHata);
                else model.FisResmiYolu = yolVeyaHata;
            }

            if (!ModelState.IsValid)
            {
                await FinansKategorileriniYukleAsync();
                return View(model);
            }

            model.Baslik = model.Baslik.Trim();
            model.IslemTuru = model.IslemTuru == "Gelir" ? "Gelir" : "Gider";
            model.KullaniciId = AktifKullaniciId;
            model.Durum = 1;

            _context.Harcamalar.Add(model);
            await _context.SaveChangesAsync();

            TempData["Mesaj"] = model.IslemTuru == "Gelir" ? "Gelir kaydedildi." : "Gider kaydedildi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var harcama = await _context.Harcamalar
                .FirstOrDefaultAsync(h => h.Id == id && h.KullaniciId == AktifKullaniciId && h.Durum == 1);

            if (harcama == null) return NotFound();

            await FinansKategorileriniYukleAsync();
            return View(harcama);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, Harcama model, IFormFile? fisResmi)
        {
            if (id != model.Id) return BadRequest();

            ModelState.Remove(nameof(model.Kullanici));
            ModelState.Remove(nameof(model.Kategori));
            ModelState.Remove(nameof(model.TekrarEdenIslem));

            var mevcut = await _context.Harcamalar
                .FirstOrDefaultAsync(h => h.Id == id && h.KullaniciId == AktifKullaniciId && h.Durum == 1);

            if (mevcut == null) return NotFound();

            if (fisResmi != null && fisResmi.Length > 0)
            {
                var (basarili, yolVeyaHata) = await FisGorseliKaydetAsync(fisResmi);
                if (!basarili) ModelState.AddModelError("fisResmi", yolVeyaHata);
                else mevcut.FisResmiYolu = yolVeyaHata;
            }

            if (!ModelState.IsValid)
            {
                model.FisResmiYolu = mevcut.FisResmiYolu;
                await FinansKategorileriniYukleAsync();
                return View(model);
            }

            mevcut.Baslik = model.Baslik.Trim();
            mevcut.IslemTuru = model.IslemTuru == "Gelir" ? "Gelir" : "Gider";
            mevcut.Tutar = model.Tutar;
            mevcut.Tarih = model.Tarih;
            mevcut.KategoriId = model.KategoriId;

            await _context.SaveChangesAsync();

            TempData["Mesaj"] = "Finans kaydı güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var harcama = await _context.Harcamalar
                .FirstOrDefaultAsync(h => h.Id == id && h.KullaniciId == AktifKullaniciId && h.Durum == 1);

            if (harcama != null)
            {
                harcama.Durum = 0;
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Kayıt çöp kutusuna taşındı.";
            }

            return RedirectToAction(nameof(Index));
        }

        // ==================== TEKRAR EDEN İŞLEMLER ====================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TekrarEkle(TekrarEdenIslem model)
        {
            ModelState.Remove(nameof(model.Kullanici));
            ModelState.Remove(nameof(model.Kategori));

            if (string.IsNullOrWhiteSpace(model.Baslik) || model.Tutar <= 0)
            {
                TempData["Mesaj"] = "Geçerli bir başlık ve tutar girin.";
                return RedirectToAction(nameof(Index), new { tab = "tekrar" });
            }

            model.Baslik = model.Baslik.Trim();
            model.IslemTuru = model.IslemTuru == "Gelir" ? "Gelir" : "Gider";
            model.Periyot = model.Periyot is "Haftalik" or "Yillik" ? model.Periyot : "Aylik";
            model.IslemGunu = Math.Clamp(model.IslemGunu, 1, 31);
            model.AktifMi = true;
            model.Durum = 1;
            model.KullaniciId = AktifKullaniciId;

            _context.TekrarEdenIslemler.Add(model);
            await _context.SaveChangesAsync();

            TempData["Mesaj"] = "Tekrar eden işlem eklendi.";
            return RedirectToAction(nameof(Index), new { tab = "tekrar" });
        }

        [HttpPost]
        public async Task<JsonResult> TekrarAktifToggle(int id)
        {
            var item = await _context.TekrarEdenIslemler
                .FirstOrDefaultAsync(t => t.Id == id && t.KullaniciId == AktifKullaniciId && t.Durum == 1);

            if (item == null) return Json(new { success = false });

            item.AktifMi = !item.AktifMi;
            await _context.SaveChangesAsync();

            return Json(new { success = true, aktifMi = item.AktifMi });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TekrarSil(int id)
        {
            var item = await _context.TekrarEdenIslemler
                .FirstOrDefaultAsync(t => t.Id == id && t.KullaniciId == AktifKullaniciId && t.Durum == 1);

            if (item != null)
            {
                item.Durum = 0;
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Tekrar eden işlem kaldırıldı.";
            }

            return RedirectToAction(nameof(Index), new { tab = "tekrar" });
        }

        // ==================== BÜTÇE LİMİTLERİ & HEDEFLER (KUMBARA) ====================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ButceLimitiGuncelle(int kategoriId, decimal? aylikLimit)
        {
            var kategori = await _context.Kategoriler
                .FirstOrDefaultAsync(k => k.Id == kategoriId && k.Tur == "Harcama" && k.Durum == 1);

            if (kategori != null)
            {
                kategori.AylikButceLimiti = aylikLimit.HasValue && aylikLimit.Value > 0 ? aylikLimit.Value : null;
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = $"{kategori.KategoriAdi} aylık bütçe limiti güncellendi.";
            }

            return RedirectToAction(nameof(Index), new { tab = "butce" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HedefEkle(FinansHedef model)
        {
            ModelState.Remove(nameof(model.Kullanici));

            if (string.IsNullOrWhiteSpace(model.Baslik) || model.HedefTutar <= 0)
            {
                TempData["Mesaj"] = "Hedef başlığı ve tutarı zorunludur.";
                return RedirectToAction(nameof(Index), new { tab = "butce" });
            }

            model.Baslik = model.Baslik.Trim();
            model.BirikenTutar = Math.Max(0, model.BirikenTutar);
            model.Durum = 1;
            model.KullaniciId = AktifKullaniciId;

            _context.FinansHedefleri.Add(model);
            await _context.SaveChangesAsync();

            TempData["Mesaj"] = "Yeni birikim hedefi oluşturuldu.";
            return RedirectToAction(nameof(Index), new { tab = "butce" });
        }

        [HttpPost]
        public async Task<JsonResult> HedefParaEkle([FromBody] HedefParaRequest request)
        {
            if (request == null || request.Tutar <= 0)
                return Json(new { success = false, message = "Geçerli bir tutar girin." });

            var hedef = await _context.FinansHedefleri
                .FirstOrDefaultAsync(f => f.Id == request.Id && f.KullaniciId == AktifKullaniciId && f.Durum == 1);

            if (hedef == null)
                return Json(new { success = false, message = "Hedef bulunamadı." });

            hedef.BirikenTutar += request.Tutar;
            await _context.SaveChangesAsync();

            var yuzde = hedef.HedefTutar > 0
                ? Math.Min(100, (int)Math.Round(hedef.BirikenTutar * 100m / hedef.HedefTutar))
                : 0;

            return Json(new
            {
                success = true,
                birikenTutar = hedef.BirikenTutar,
                hedefTutar = hedef.HedefTutar,
                yuzde
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HedefSil(int id)
        {
            var hedef = await _context.FinansHedefleri
                .FirstOrDefaultAsync(f => f.Id == id && f.KullaniciId == AktifKullaniciId && f.Durum == 1);

            if (hedef != null)
            {
                hedef.Durum = 0;
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Hedef kaldırıldı.";
            }

            return RedirectToAction(nameof(Index), new { tab = "butce" });
        }

        private async Task<(bool Basarili, string YolVeyaHata)> FisGorseliKaydetAsync(IFormFile dosya)
        {
            if (dosya.Length > MaxDosyaBoyutu)
                return (false, "Fiş görseli en fazla 5 MB olabilir.");

            var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
            if (!IzinliUzantilar.Contains(uzanti))
                return (false, "Sadece JPG, PNG, WEBP veya GIF görselleri yüklenebilir.");

            var hedefKlasor = Path.Combine(_env.WebRootPath, "FisImages");
            Directory.CreateDirectory(hedefKlasor);

            var benzersizAd = $"{Guid.NewGuid():N}{uzanti}";
            var tamYol = Path.Combine(hedefKlasor, benzersizAd);

            await using var stream = new FileStream(tamYol, FileMode.Create);
            await dosya.CopyToAsync(stream);

            return (true, $"/FisImages/{benzersizAd}");
        }

        private async Task FinansKategorileriniYukleAsync()
        {
            var kategoriler = await _context.Kategoriler
                .AsNoTracking()
                .Where(k => (k.Tur == "Harcama" || k.Tur == "Gelir") && k.Durum == 1)
                .OrderBy(k => k.KategoriAdi)
                .ToListAsync();

            ViewBag.TumFinansKategorileri = kategoriler;
        }
    }

    public class HedefParaRequest
    {
        public int Id { get; set; }
        public decimal Tutar { get; set; }
    }
}
