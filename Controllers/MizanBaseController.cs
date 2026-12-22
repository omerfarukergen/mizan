using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mizan.Controllers
{
    /// <summary>
    /// Yetkilendirilmiş tüm Mizan controller'ları için ortak taban sınıf.
    /// Aktif kullanıcı bilgileri ve standart AJAX hata yanıtları tek merkezde toplanır.
    /// </summary>
    [Authorize]
    public abstract class MizanBaseController : Controller
    {
        protected int AktifKullaniciId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        protected string AktifKullaniciRol => User.FindFirstValue(ClaimTypes.Role) ?? "User";

        protected bool IsAdmin => User.IsInRole("Admin");

        protected JsonResult AjaxHata(string mesaj, int? durumKodu = null)
        {
            if (durumKodu.HasValue)
            {
                Response.StatusCode = durumKodu.Value;
            }

            return Json(new { success = false, message = mesaj });
        }
    }
}
