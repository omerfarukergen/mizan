using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Mizan.Models.ViewModels;
using Mizan.Services;

namespace Mizan.ViewComponents
{
    /// <summary>Menüde sayfa adının yanındaki sayı. Sonradan core.js günceller.</summary>
    public class MenuSayisiViewComponent : ViewComponent
    {
        private readonly IHaftaService _haftaService;

        public MenuSayisiViewComponent(IHaftaService haftaService)
        {
            _haftaService = haftaService;
        }

        public async Task<IViewComponentResult> InvokeAsync(string tur)
        {
            var sayi = 0;
            if (int.TryParse(HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier), out var kullaniciId))
            {
                // İki sayı tek sorguda gelir, aynı istekte ikinci kez sorulmaz
                if (HttpContext.Items[nameof(MenuSayilari)] is not MenuSayilari sayilar)
                {
                    sayilar = await _haftaService.MenuSayilariAsync(kullaniciId);
                    HttpContext.Items[nameof(MenuSayilari)] = sayilar;
                }

                sayi = tur == "bugun" ? sayilar.Bugun : sayilar.Gorev;
            }

            ViewData["Tur"] = tur;
            return View(sayi);
        }
    }
}
