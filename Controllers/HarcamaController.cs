using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Mizan.Models;
using Mizan.Services;

namespace Mizan.Controllers
{
    public class HarcamaController : MizanBaseController
    {
        private readonly IFinansService _finansService;
        private readonly IWebHostEnvironment _env;

        private const long MaxDosyaBoyutu = 5 * 1024 * 1024; // 5 MB

        public HarcamaController(IFinansService finansService, IWebHostEnvironment env)
        {
            _finansService = finansService;
            _env = env;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? tab,
            string? islemTuru,
            string? arama,
            int? kategoriId,
            DateTime? baslangic,
            DateTime? bitis,
            int sayfa = 1,
            CancellationToken cancellationToken = default)
        {
            var model = await _finansService.FinansPaneliGetirAsync(
                AktifKullaniciId, tab, islemTuru, arama, kategoriId, baslangic, bitis, sayfa, cancellationToken);

            ViewBag.IslemTuru = islemTuru;
            ViewBag.Arama = arama;
            ViewBag.KategoriId = kategoriId;
            ViewBag.Baslangic = baslangic?.ToString("yyyy-MM-dd");
            ViewBag.Bitis = bitis?.ToString("yyyy-MM-dd");
            ViewBag.Kategoriler = new SelectList(model.TumFinansKategorileri, "Id", "KategoriAdi", kategoriId);

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> CsvIndir(
            string? islemTuru,
            string? arama,
            int? kategoriId,
            DateTime? baslangic,
            DateTime? bitis,
            CancellationToken cancellationToken = default)
        {
            var (icerik, dosyaAdi) = await _finansService.CsvOlusturAsync(
                AktifKullaniciId, islemTuru, arama, kategoriId, baslangic, bitis, cancellationToken);

            return File(icerik, "text/csv; charset=utf-8", dosyaAdi);
        }

        [HttpGet]
        public async Task<IActionResult> Olustur(string? islemTuru, decimal? tutar, string? hesaplamaNotu)
        {
            var tur = islemTuru == "Gelir" ? "Gelir" : "Gider";
            ViewBag.TumFinansKategorileri = await _finansService.FinansKategorileriniGetirAsync(AktifKullaniciId);
            return View(new Harcama
            {
                Tarih = DateTime.Today,
                IslemTuru = tur,
                Tutar = tutar ?? 0m,
                HesaplamaNotu = hesaplamaNotu
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Olustur(
            [Bind("Baslik,Tutar,Tarih,IslemTuru,Ikon,HesaplamaNotu,KategoriId")] Harcama model,
            IFormFile? fisResmi,
            bool tekrarEdenOlsun = false,
            string? periyot = "Aylik",
            int? islemGunu = null,
            bool buDonemIsle = false)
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
                FisSil(model.FisResmiYolu);
                model.FisResmiYolu = null;
                ViewBag.TumFinansKategorileri = await _finansService.FinansKategorileriniGetirAsync(AktifKullaniciId);
                return View(model);
            }

            TempData["Mesaj"] = await _finansService.IslemOlusturAsync(
                AktifKullaniciId, model, tekrarEdenOlsun, periyot, islemGunu, buDonemIsle);

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var harcama = await _finansService.IslemGetirAsync(AktifKullaniciId, id);
            if (harcama == null) return NotFound();

            ViewBag.TumFinansKategorileri = await _finansService.FinansKategorileriniGetirAsync(AktifKullaniciId);
            return View(harcama);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(
            int id,
            [Bind("Id,Baslik,Tutar,Tarih,IslemTuru,Ikon,HesaplamaNotu,KategoriId")] Harcama model,
            IFormFile? fisResmi)
        {
            if (id != model.Id) return BadRequest();

            ModelState.Remove(nameof(model.Kullanici));
            ModelState.Remove(nameof(model.Kategori));
            ModelState.Remove(nameof(model.TekrarEdenIslem));

            var mevcut = await _finansService.IslemGetirAsync(AktifKullaniciId, id);
            if (mevcut == null) return NotFound();

            string? yeniFisYolu = null;
            if (fisResmi != null && fisResmi.Length > 0)
            {
                var (basarili, yolVeyaHata) = await FisGorseliKaydetAsync(fisResmi);
                if (!basarili) ModelState.AddModelError("fisResmi", yolVeyaHata);
                else yeniFisYolu = yolVeyaHata;
            }

            var eskiFisYolu = mevcut.FisResmiYolu;
            if (!ModelState.IsValid)
            {
                FisSil(yeniFisYolu);
                model.FisResmiYolu = eskiFisYolu;
                ViewBag.TumFinansKategorileri = await _finansService.FinansKategorileriniGetirAsync(AktifKullaniciId);
                return View(model);
            }

            await _finansService.IslemGuncelleAsync(AktifKullaniciId, id, model, yeniFisYolu);
            if (yeniFisYolu != null) FisSil(eskiFisYolu);
            TempData["Mesaj"] = "Finans kaydı güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            if (await _finansService.IslemSilAsync(AktifKullaniciId, id))
            {
                TempData["Mesaj"] = "Kayıt çöp kutusuna taşındı.";
            }

            return RedirectToAction(nameof(Index));
        }

        // ==================== HIZLI İŞLEM & KOPYALA ====================

        [HttpPost]
        public async Task<JsonResult> HizliIslemEkle([FromBody] HizliFinansIslemRequest request)
        {
            var (basarili, mesaj) = await _finansService.HizliIslemEkleAsync(AktifKullaniciId, request);
            return basarili ? Json(new { success = true, message = mesaj }) : AjaxHata(mesaj);
        }

        [HttpPost]
        public async Task<JsonResult> IslemKopyala(int id)
        {
            var (basarili, yeniId, baslik, hata) = await _finansService.IslemKopyalaAsync(AktifKullaniciId, id);
            return basarili
                ? Json(new { success = true, id = yeniId, baslik })
                : AjaxHata(hata ?? "Kayıt bulunamadı.");
        }

        [HttpPost]
        public async Task<JsonResult> HizliTekrarEkle([FromBody] HizliTekrarHarcamaRequest request)
        {
            var (basarili, id, baslik, tutar, hata) = await _finansService.HizliTekrarEkleAsync(AktifKullaniciId, request);
            return basarili
                ? Json(new { success = true, id, baslik, tutar })
                : AjaxHata(hata ?? "Geçersiz harcama.");
        }

        // ==================== ÖZEL KULLANICI KATEGORİLERİ ====================

        [HttpPost]
        public async Task<JsonResult> OzelKategoriEkle([FromBody] OzelKategoriEkleRequest request)
        {
            var (basarili, kategori, hata) = await _finansService.OzelKategoriEkleAsync(AktifKullaniciId, request);
            if (!basarili || kategori == null)
                return AjaxHata(hata ?? "Kategori eklenemedi.");

            return Json(new
            {
                success = true,
                id = kategori.Id,
                kategoriAdi = kategori.KategoriAdi,
                tur = kategori.Tur,
                islemTuru = kategori.Tur == "Gelir" ? "Gelir" : "Gider",
                ikon = kategori.Ikon,
                renk = kategori.Renk
            });
        }

        [HttpPost]
        public async Task<JsonResult> OzelKategoriSil(int id)
        {
            var silindi = await _finansService.OzelKategoriSilAsync(AktifKullaniciId, id);
            return silindi
                ? Json(new { success = true })
                : AjaxHata("Sadece kendi eklediğiniz özel kategorileri silebilirsiniz.");
        }

        // ==================== TEKRAR EDEN İŞLEMLER ====================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TekrarEkle(
            [Bind("Baslik,Tutar,IslemTuru,Periyot,IslemGunu,KategoriId")] TekrarEdenIslem model)
        {
            ModelState.Remove(nameof(model.Kullanici));
            ModelState.Remove(nameof(model.Kategori));

            var (basarili, mesaj) = await _finansService.TekrarEkleAsync(AktifKullaniciId, model);
            TempData[basarili ? "Mesaj" : "Hata"] = mesaj;
            return RedirectToAction(nameof(Index), new { tab = "tekrar" });
        }

        [HttpPost]
        public async Task<JsonResult> TekrarAktifToggle(int id)
        {
            var (basarili, aktifMi) = await _finansService.TekrarAktifToggleAsync(AktifKullaniciId, id);
            return basarili ? Json(new { success = true, aktifMi }) : AjaxHata("Tekrar eden işlem bulunamadı.");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TekrarSil(int id)
        {
            if (await _finansService.TekrarSilAsync(AktifKullaniciId, id))
            {
                TempData["Mesaj"] = "Tekrar eden işlem kaldırıldı.";
            }

            return RedirectToAction(nameof(Index), new { tab = "tekrar" });
        }

        // ==================== BÜTÇE LİMİTLERİ & HEDEFLER ====================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ButceLimitiGuncelle(int kategoriId, decimal? aylikLimit)
        {
            var mesaj = await _finansService.ButceLimitiGuncelleAsync(AktifKullaniciId, kategoriId, aylikLimit);
            if (!string.IsNullOrEmpty(mesaj))
            {
                TempData["Mesaj"] = mesaj;
            }

            return RedirectToAction(nameof(Index), new { tab = "butce" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HedefEkle(
            [Bind("Baslik,HedefTutar,BirikenTutar,HedefTarih")] FinansHedef model)
        {
            ModelState.Remove(nameof(model.Kullanici));

            var (basarili, mesaj) = await _finansService.HedefEkleAsync(AktifKullaniciId, model);
            TempData[basarili ? "Mesaj" : "Hata"] = mesaj;
            return RedirectToAction(nameof(Index), new { tab = "butce" });
        }

        [HttpPost]
        public async Task<JsonResult> HedefParaEkle([FromBody] HedefParaRequest request)
        {
            if (request == null) return AjaxHata("Geçerli bir tutar girin.");

            var (basarili, birikenTutar, hedefTutar, yuzde, hata) =
                await _finansService.HedefParaEkleAsync(AktifKullaniciId, request.Id, request.Tutar);

            return basarili
                ? Json(new { success = true, birikenTutar, hedefTutar, yuzde })
                : AjaxHata(hata ?? "Hedef güncellenemedi.");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HedefSil(int id)
        {
            if (await _finansService.HedefSilAsync(AktifKullaniciId, id))
            {
                TempData["Mesaj"] = "Hedef kaldırıldı.";
            }

            return RedirectToAction(nameof(Index), new { tab = "butce" });
        }

        private void FisSil(string? yol) => DosyaDogrulamaHelper.GuvenliGorselSil(_env.WebRootPath, yol);

        private Task<(bool Basarili, string YolVeyaHata)> FisGorseliKaydetAsync(IFormFile dosya)
        {
            return DosyaDogrulamaHelper.GuvenliGorselKaydetAsync(
                dosya,
                _env.WebRootPath,
                "FisImages",
                MaxDosyaBoyutu,
                gifIzinli: true);
        }
    }

    public class HedefParaRequest
    {
        public int Id { get; set; }
        public decimal Tutar { get; set; }
    }

    public class HizliTekrarHarcamaRequest
    {
        public string Baslik { get; set; } = string.Empty;
        public decimal Tutar { get; set; }
        public int? KategoriId { get; set; }
        public string? Ikon { get; set; }
    }

    public class HizliFinansIslemRequest
    {
        public string Baslik { get; set; } = string.Empty;
        public decimal Tutar { get; set; }
        public string IslemTuru { get; set; } = "Gider";
        public int? KategoriId { get; set; }
        public string? Ikon { get; set; }
        public string? HesaplamaNotu { get; set; }
        public DateTime? Tarih { get; set; }
        public bool TekrarEdenOlsun { get; set; }
        public string? Periyot { get; set; }
        public int? IslemGunu { get; set; }
        public bool BuDonemIsle { get; set; } = true;
    }

    public class OzelKategoriEkleRequest
    {
        public string KategoriAdi { get; set; } = string.Empty;
        public string IslemTuru { get; set; } = "Gider";
        public string? Ikon { get; set; }
        public string? Renk { get; set; }
        public decimal? AylikButceLimiti { get; set; }
    }
}
