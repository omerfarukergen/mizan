using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Mizan.Controllers
{
    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        [HttpGet("/Home/Error")]
        public IActionResult Error()
        {
            var feature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
            if (feature?.Error != null)
            {
                _logger.LogError(
                    feature.Error,
                    "İşlenmeyen sunucu hatası. Yol: {Path}, İzleme: {TraceId}",
                    feature.Path,
                    HttpContext.TraceIdentifier);
            }

            ViewData["TraceId"] = HttpContext.TraceIdentifier;
            return DurumKodu(StatusCodes.Status500InternalServerError);
        }

        // POST isteklerinde de gerçek durum kodu dönsün diye fiil kısıtı yok (core.js 400/401'i ayrı ele alır)
        [Route("/Home/DurumKodu/{kod:int}")]
        [IgnoreAntiforgeryToken]
        public IActionResult DurumKodu(int kod)
        {
            Response.StatusCode = kod;

            var (baslik, aciklama) = kod switch
            {
                400 => ("İstek doğrulanamadı", "Sayfa uzun süre açık kalmış olabilir. Yenileyip tekrar dene."),
                403 => ("Bu sayfaya iznin yok", "Bu bölümü yalnız yönetici açabilir."),
                404 => ("Sayfa bulunamadı", "Silinmiş, taşınmış ya da adresi yanlış yazılmış olabilir."),
                500 => ("Bir şeyler ters gitti", "Sorun uygulamada, kayıtlı bilgilerin duruyor. Biraz sonra tekrar dene."),
                _ => ("İstek tamamlanamadı", $"Sunucu {kod} koduyla yanıt verdi.")
            };

            if (JsonIstegiMi())
            {
                return Json(new
                {
                    success = false,
                    statusCode = kod,
                    message = aciklama
                });
            }

            ViewData["Baslik"] = baslik;
            ViewData["Aciklama"] = aciklama;
            return View(nameof(DurumKodu));
        }

        private bool JsonIstegiMi()
        {
            var accept = Request.Headers.Accept.ToString();
            return accept.Contains("application/json", StringComparison.OrdinalIgnoreCase) &&
                   !accept.Contains("text/html", StringComparison.OrdinalIgnoreCase);
        }
    }
}
