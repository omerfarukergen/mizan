using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models;

namespace Mizan.Controllers
{
    [Authorize]
    public class OdakController : Controller
    {
        private readonly MizanDbContext _context;

        public OdakController(MizanDbContext context)
        {
            _context = context;
        }

        private int AktifKullaniciId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpPost]
        public async Task<JsonResult> OturumKaydet([FromBody] OdakOturumRequest request)
        {
            if (request == null || request.SureDakika <= 0)
            {
                return Json(new { success = false, message = "Geçerli bir odak süresi bulunamadı." });
            }

            var kullaniciId = AktifKullaniciId;
            int? gecerliGorevId = null;

            if (request.GorevId.HasValue)
            {
                var gorevVar = await _context.Gorevler
                    .AnyAsync(g => g.Id == request.GorevId.Value && g.KullaniciId == kullaniciId && g.Durum == 1);
                if (gorevVar)
                {
                    gecerliGorevId = request.GorevId.Value;
                }
            }

            var bitis = request.BitisZamani ?? DateTime.Now;
            var baslangic = request.BaslangicZamani ?? bitis.AddMinutes(-request.SureDakika);
            var mod = request.Mod is "Pomodoro" or "GeriSayim" or "Kronometre"
                ? request.Mod
                : "Pomodoro";

            var oturum = new OdakOturumu
            {
                Mod = mod,
                SureDakika = Math.Clamp(request.SureDakika, 1, 600),
                BaslangicZamani = baslangic,
                BitisZamani = bitis,
                GorevId = gecerliGorevId,
                KullaniciId = kullaniciId
            };

            _context.OdakOturumlari.Add(oturum);
            await _context.SaveChangesAsync();

            var bugunBasi = DateTime.Today;
            var yarinBasi = bugunBasi.AddDays(1);

            var bugunkuOdakDakika = await _context.OdakOturumlari
                .AsNoTracking()
                .Where(o => o.KullaniciId == kullaniciId && o.BaslangicZamani >= bugunBasi && o.BaslangicZamani < yarinBasi)
                .SumAsync(o => (int?)o.SureDakika) ?? 0;

            return Json(new
            {
                success = true,
                id = oturum.Id,
                sureDakika = oturum.SureDakika,
                bugunkuOdakDakika
            });
        }
    }

    public class OdakOturumRequest
    {
        public string Mod { get; set; } = "Pomodoro";
        public int SureDakika { get; set; }
        public DateTime? BaslangicZamani { get; set; }
        public DateTime? BitisZamani { get; set; }
        public int? GorevId { get; set; }
    }
}
