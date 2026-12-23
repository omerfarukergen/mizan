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

            Response.StatusCode = StatusCodes.Status500InternalServerError;

            if (JsonIstegiMi())
            {
                return Json(new
                {
                    success = false,
                    statusCode = 500,
                    message = "Beklenmeyen bir sunucu hatası oluştu. Lütfen biraz sonra tekrar deneyin."
                });
            }

            ViewData["TraceId"] = HttpContext.TraceIdentifier;
            return View();
        }

        // POST isteklerinde de gerçek durum kodu dönsün diye fiil kısıtı yok (core.js 400/401'i ayrı ele alır)
        [Route("/Home/DurumKodu/{kod:int}")]
        [IgnoreAntiforgeryToken]
        public IActionResult DurumKodu(int kod)
        {
            Response.StatusCode = kod;

            var (baslik, aciklama, ikon) = kod switch
            {
                400 => ("Geçersiz İstek", "Gönderilen istek doğrulanamadı veya güvenlik anahtarı süresi doldu. Sayfayı yenileyip tekrar deneyebilirsin.", "⚠️"),
                403 => ("Erişim İzni Yok", "Bu sayfayı veya işlemi görüntülemek için yetkin bulunmuyor.", "🔒"),
                404 => ("Sayfa Bulunamadı", "Aradığın sayfa taşınmış, silinmiş ya da adres hatalı yazılmış olabilir.", "🧭"),
                500 => ("Sunucu Hatası", "İşlem sırasında beklenmeyen bir sorun oluştu. Birkaç saniye sonra tekrar deneyebilirsin.", "🛠️"),
                _ => ($"Durum Kodu: {kod}", "İsteğin şu anda tamamlanamadı. Panele dönerek devam edebilirsin.", "ℹ️")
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

            ViewData["Kod"] = kod;
            ViewData["Baslik"] = baslik;
            ViewData["Aciklama"] = aciklama;
            ViewData["Ikon"] = ikon;
            return View();
        }

        private bool JsonIstegiMi()
        {
            var accept = Request.Headers.Accept.ToString();
            return accept.Contains("application/json", StringComparison.OrdinalIgnoreCase) &&
                   !accept.Contains("text/html", StringComparison.OrdinalIgnoreCase);
        }
    }
}
