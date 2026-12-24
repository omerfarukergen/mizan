using Microsoft.AspNetCore.Mvc;
using Mizan.Models.ViewModels;
using Mizan.Services;

namespace Mizan.Controllers
{
    public class AjandaController : MizanBaseController
    {
        private readonly IPanelService _panelService;
        private readonly IHaftaService _haftaService;

        public AjandaController(IPanelService panelService, IHaftaService haftaService)
        {
            _panelService = panelService;
            _haftaService = haftaService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            return View(await _haftaService.HaftaGetirAsync(AktifKullaniciId, cancellationToken: cancellationToken));
        }

        /// <summary>Bir kayıt değişince ekranın yenilenecek parçaları.</summary>
        [HttpGet]
        public async Task<IActionResult> Hafta(DateTime? acik, CancellationToken cancellationToken)
        {
            return PartialView("_Hafta", await _haftaService.HaftaGetirAsync(AktifKullaniciId, acik, cancellationToken));
        }

        [HttpGet]
        public async Task<JsonResult> MenuSayilari(CancellationToken cancellationToken)
        {
            return Json(await _haftaService.MenuSayilariAsync(AktifKullaniciId, cancellationToken));
        }

        [HttpPost]
        public async Task<JsonResult> GecikenleriTasi(CancellationToken cancellationToken)
        {
            return Json(new { success = true, sayi = await _panelService.GecikenleriTasiAsync(AktifKullaniciId, cancellationToken) });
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
