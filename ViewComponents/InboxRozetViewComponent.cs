using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;

namespace Mizan.ViewComponents
{
    public class InboxRozetViewComponent : ViewComponent
    {
        private readonly MizanDbContext _context;

        public InboxRozetViewComponent(MizanDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var userIdClaim = HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int kullaniciId))
            {
                return View(0);
            }

            var bekleyen = await _context.GelenKutusu
                .AsNoTracking()
                .CountAsync(g => g.KullaniciId == kullaniciId && g.Durum == 1 && !g.IslendiMi);

            return View(bekleyen);
        }
    }
}
