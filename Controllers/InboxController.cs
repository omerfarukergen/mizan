using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models;

namespace Mizan.Controllers
{
    [Authorize]
    public class InboxController : Controller
    {
        private readonly MizanDbContext _context;

        public InboxController(MizanDbContext context)
        {
            _context = context;
        }

        private int AktifKullaniciId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var kayitlar = await _context.GelenKutusu
                .AsNoTracking()
                .Where(g => g.KullaniciId == AktifKullaniciId && g.Durum == 1 && !g.IslendiMi)
                .OrderByDescending(g => g.OlusturmaTarihi)
                .ToListAsync();

            return View(kayitlar);
        }

        [HttpPost]
        public async Task<JsonResult> HizliEkle([FromBody] InboxEkleRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Icerik))
            {
                return Json(new { success = false, message = "Bir şeyler yazmalısın." });
            }

            var kullaniciId = AktifKullaniciId;
            var kayit = new GelenKutusuKaydi
            {
                Icerik = request.Icerik.Trim(),
                OlusturmaTarihi = DateTime.Now,
                IslendiMi = false,
                Durum = 1,
                KullaniciId = kullaniciId
            };

            _context.GelenKutusu.Add(kayit);
            await _context.SaveChangesAsync();

            var bekleyenSayisi = await _context.GelenKutusu
                .AsNoTracking()
                .CountAsync(g => g.KullaniciId == kullaniciId && g.Durum == 1 && !g.IslendiMi);

            return Json(new
            {
                success = true,
                id = kayit.Id,
                icerik = kayit.Icerik,
                tarih = kayit.OlusturmaTarihi.ToString("dd MMM HH:mm"),
                bekleyenSayisi
            });
        }

        [HttpPost]
        public async Task<JsonResult> GoreveCevir(int id)
        {
            var kullaniciId = AktifKullaniciId;
            var kayit = await _context.GelenKutusu
                .FirstOrDefaultAsync(g => g.Id == id && g.KullaniciId == kullaniciId && g.Durum == 1 && !g.IslendiMi);

            if (kayit == null)
                return Json(new { success = false, message = "Kayıt bulunamadı." });

            var varsayilanKategori = await _context.Kategoriler
                .FirstOrDefaultAsync(k => k.Tur == "Gorev" && k.Durum == 1);

            var baslik = kayit.Icerik.Length > 180 ? kayit.Icerik[..180] : kayit.Icerik;
            _context.Gorevler.Add(new Gorev
            {
                Baslik = baslik,
                SonTarih = DateTime.Today,
                Oncelik = "Orta",
                TamamlandiMi = false,
                Durum = 1,
                KategoriId = varsayilanKategori?.Id,
                KullaniciId = kullaniciId
            });

            kayit.IslendiMi = true;
            await _context.SaveChangesAsync();

            var bekleyenSayisi = await _context.GelenKutusu
                .AsNoTracking()
                .CountAsync(g => g.KullaniciId == kullaniciId && g.Durum == 1 && !g.IslendiMi);

            var bekleyenGorev = await _context.Gorevler
                .AsNoTracking()
                .CountAsync(g => g.KullaniciId == kullaniciId && g.Durum == 1 && !g.TamamlandiMi);

            return Json(new { success = true, bekleyenSayisi, bekleyenGorev });
        }

        [HttpPost]
        public async Task<JsonResult> NotaCevir(int id)
        {
            var kullaniciId = AktifKullaniciId;
            var kayit = await _context.GelenKutusu
                .FirstOrDefaultAsync(g => g.Id == id && g.KullaniciId == kullaniciId && g.Durum == 1 && !g.IslendiMi);

            if (kayit == null)
                return Json(new { success = false, message = "Kayıt bulunamadı." });

            var varsayilanKategori = await _context.Kategoriler
                .FirstOrDefaultAsync(k => k.Tur == "Not" && k.Durum == 1);

            var baslik = kayit.Icerik.Length > 70 ? kayit.Icerik[..70] + "..." : kayit.Icerik;
            var notKaydi = new NotKaydi
            {
                Baslik = baslik,
                Icerik = kayit.Icerik,
                OlusturmaTarihi = DateTime.Now,
                GuncellemeTarihi = DateTime.Now,
                SabitlendiMi = false,
                Durum = 1,
                KategoriId = varsayilanKategori?.Id,
                KullaniciId = kullaniciId
            };

            _context.Notlar.Add(notKaydi);
            kayit.IslendiMi = true;
            await _context.SaveChangesAsync();

            var bekleyenSayisi = await _context.GelenKutusu
                .AsNoTracking()
                .CountAsync(g => g.KullaniciId == kullaniciId && g.Durum == 1 && !g.IslendiMi);

            return Json(new { success = true, notId = notKaydi.Id, bekleyenSayisi });
        }

        [HttpPost]
        public async Task<JsonResult> Sil(int id)
        {
            var kullaniciId = AktifKullaniciId;
            var kayit = await _context.GelenKutusu
                .FirstOrDefaultAsync(g => g.Id == id && g.KullaniciId == kullaniciId && g.Durum == 1);

            if (kayit == null)
                return Json(new { success = false, message = "Kayıt bulunamadı." });

            kayit.Durum = 0;
            await _context.SaveChangesAsync();

            var bekleyenSayisi = await _context.GelenKutusu
                .AsNoTracking()
                .CountAsync(g => g.KullaniciId == kullaniciId && g.Durum == 1 && !g.IslendiMi);

            return Json(new { success = true, bekleyenSayisi });
        }
    }

    public class InboxEkleRequest
    {
        public string Icerik { get; set; } = string.Empty;
    }
}
