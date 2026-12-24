using Microsoft.AspNetCore.Mvc;
using Mizan.Data;
using Mizan.Models;
using Mizan.Services;

namespace Mizan.Controllers
{
    public class TakvimController : MizanBaseController
    {
        private readonly MizanDbContext _context;
        private readonly IHaftaService _haftaService;

        public TakvimController(MizanDbContext context, IHaftaService haftaService)
        {
            _context = context;
            _haftaService = haftaService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(DateTime? gun, CancellationToken cancellationToken)
        {
            var secili = gun is { Year: >= 1900 and <= 2200 } g ? g : DateTime.Today;
            return View(await _haftaService.AyGetirAsync(AktifKullaniciId, secili, cancellationToken));
        }

        /// <summary>Takvim'de ve Bugün'de seçilen güne tek satırla iş ekler.</summary>
        [HttpPost]
        public async Task<JsonResult> HizliGorevEkle([FromBody] TakvimGorevRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Baslik)) return AjaxHata("Ne yapacağını yaz.");
            if (request.Baslik.Trim().Length > 200) return AjaxHata("En çok 200 karakter yazabilirsin.");

            _context.Gorevler.Add(new Gorev
            {
                Baslik = request.Baslik.Trim(),
                SonTarih = request.Tarih.Date,
                Oncelik = "Orta",
                Durum = 1,
                KullaniciId = AktifKullaniciId
            });
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
    }

    public class TakvimGorevRequest
    {
        public string Baslik { get; set; } = string.Empty;
        public DateTime Tarih { get; set; }
    }
}
