using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Mizan.Services
{
    /// <summary>
    /// Varsayılan parolayla ("1234") giriş yapan kullanıcıyı, parolasını değiştirene kadar parola belirleme ekranında tutar.
    /// </summary>
    public class ParolaDegistirmeFiltresi : IActionFilter
    {
        public const string ClaimTuru = "ParolaDegistirmeli";
        public const string VarsayilanParola = "1234";
        public const string Mesaj = "Sayfaların açılması için önce yeni bir parola belirle.";

        public void OnActionExecuting(ActionExecutingContext context)
        {
            if (!context.HttpContext.User.HasClaim(ClaimTuru, "1")) return;

            if (context.ActionDescriptor is ControllerActionDescriptor aksiyon &&
                (aksiyon.ControllerName == "Home" ||
                 aksiyon.ControllerName == "Account" && aksiyon.ActionName is "Profil" or "SifreDegistir" or "Logout"))
            {
                return;
            }

            var accept = context.HttpContext.Request.Headers.Accept.ToString();
            if (accept.Contains("application/json", StringComparison.OrdinalIgnoreCase) &&
                !accept.Contains("text/html", StringComparison.OrdinalIgnoreCase))
            {
                context.Result = new JsonResult(new { success = false, message = Mesaj })
                {
                    StatusCode = StatusCodes.Status403Forbidden
                };
                return;
            }

            // Sekmeye basan kişi neden aynı sayfada kaldığını görmeli
            if (context.Controller is Controller sayfa) sayfa.TempData["Hata"] = Mesaj;
            context.Result = new RedirectToActionResult("Profil", "Account", null);
        }

        public void OnActionExecuted(ActionExecutedContext context)
        {
        }
    }
}
