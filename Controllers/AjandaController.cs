using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Mizan.Models.ViewModels;
using Mizan.Services;

namespace Mizan.Controllers
{
    public class AjandaController : MizanBaseController
    {
        private readonly IPanelService _panelService;

        public AjandaController(IPanelService panelService)
        {
            _panelService = panelService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var fallbackAd = User.FindFirstValue("AdSoyad") ?? User.Identity?.Name;
            var model = await _panelService.PanelVerisiGetirAsync(AktifKullaniciId, fallbackAd, cancellationToken);
            return View(model);
        }

        [HttpGet]
        public async Task<JsonResult> HizliAra(string? q, CancellationToken cancellationToken)
        {
            var sonuc = await _panelService.HizliAraAsync(AktifKullaniciId, q, cancellationToken);
            return Json(sonuc);
        }

        [HttpPost]
        public async Task<JsonResult> AsistanaSor([FromBody] AsistanSoruRequest request, CancellationToken cancellationToken)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Mesaj))
                return AjaxHata("Lütfen bir mesaj yazın.");

            var sonuc = await _panelService.AsistanaSorAsync(AktifKullaniciId, request.Mesaj, cancellationToken);
            return Json(sonuc);
        }

        [HttpPost]
        public async Task<JsonResult> AsistanIslemKaydet([FromBody] AsistanIslemDto request, CancellationToken cancellationToken)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Baslik))
                return AjaxHata("Geçersiz işlem verisi.");

            var sonuc = await _panelService.AsistanIslemKaydetAsync(AktifKullaniciId, request, cancellationToken);
            return Json(sonuc);
        }

        [HttpPost]
        public async Task<JsonResult> HizliHarcamaKaydet([FromBody] HizliHarcamaRequest request, CancellationToken cancellationToken)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Baslik) || request.Tutar <= 0)
                return AjaxHata("Geçersiz işlem bilgisi.");

            var sonuc = await _panelService.HizliHarcamaKaydetAsync(AktifKullaniciId, request, cancellationToken);
            return Json(sonuc);
        }

        [HttpPost]
        public async Task<JsonResult> HizliGorevKaydet([FromBody] HizliGorevRequest request, CancellationToken cancellationToken)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Baslik))
                return AjaxHata("Geçersiz görev bilgisi.");

            var sonuc = await _panelService.HizliGorevKaydetAsync(AktifKullaniciId, request, cancellationToken);
            return Json(sonuc);
        }

        [HttpPost]
        public async Task<JsonResult> GunuKapat([FromBody] GunuKapatRequest request, CancellationToken cancellationToken)
        {
            if (request == null) return AjaxHata("Geçersiz gün sonu isteği.");

            var sonuc = await _panelService.GunuKapatAsync(AktifKullaniciId, request, cancellationToken);
            return Json(sonuc);
        }

        [HttpPost]
        public async Task<JsonResult> OnemliGunEkle([FromBody] OnemliGunRequest request, CancellationToken cancellationToken)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Baslik))
                return AjaxHata("Başlık zorunludur.");

            var sonuc = await _panelService.OnemliGunEkleAsync(AktifKullaniciId, request, cancellationToken);
            return Json(sonuc);
        }

        [HttpPost]
        public async Task<JsonResult> OnemliGunSil(int id, CancellationToken cancellationToken)
        {
            var silindi = await _panelService.OnemliGunSilAsync(AktifKullaniciId, id, cancellationToken);
            return silindi ? Json(new { success = true }) : AjaxHata("Önemli gün bulunamadı.");
        }
    }

    public class AsistanSoruRequest
    {
        public string Mesaj { get; set; } = string.Empty;
    }

    public class HizliHarcamaRequest
    {
        public string Baslik { get; set; } = string.Empty;
        public decimal Tutar { get; set; }
        public string? IslemTuru { get; set; }
        public string? TahminiKategori { get; set; }
        public DateTime? Tarih { get; set; }
    }

    public class HizliGorevRequest
    {
        public string Baslik { get; set; } = string.Empty;
        public DateTime? TahminiSonTarih { get; set; }
        public string? Oncelik { get; set; }
    }

    public class GunuKapatRequest
    {
        public bool YarinaAktar { get; set; } = true;
        public string Mod { get; set; } = "Sakin";
        public string? GunSonuNotu { get; set; }
    }

    public class OnemliGunRequest
    {
        public string Baslik { get; set; } = string.Empty;
        public DateTime HedefTarih { get; set; }
        public string? Aciklama { get; set; }
    }
}
