using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models.ViewModels;

namespace Mizan.Controllers
{
    [Authorize]
    public class RaporController : Controller
    {
        private readonly MizanDbContext _context;

        public RaporController(MizanDbContext context)
        {
            _context = context;
        }

        private int AktifKullaniciId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var kullaniciId = AktifKullaniciId;
            var bitis = DateTime.Today;
            var baslangic = bitis.AddDays(-6); // Son 7 gün (bugün dahil)
            var aralikSonu = bitis.AddDays(1);

            // Görevler (son 7 güne denk gelen veya aktif olanlar)
            var haftalikGorevler = await _context.Gorevler
                .AsNoTracking()
                .Where(g => g.KullaniciId == kullaniciId && g.Durum == 1 &&
                    (g.SonTarih == null || (g.SonTarih >= baslangic && g.SonTarih < aralikSonu)))
                .ToListAsync();

            var toplamGorev = haftalikGorevler.Count;
            var tamamlananGorev = haftalikGorevler.Count(g => g.TamamlandiMi);

            // Odak oturumları (son 7 gün)
            var odakOturumlari = await _context.OdakOturumlari
                .AsNoTracking()
                .Include(o => o.Gorev)
                .Where(o => o.KullaniciId == kullaniciId && o.BaslangicZamani >= baslangic && o.BaslangicZamani < aralikSonu)
                .ToListAsync();

            var toplamOdak = odakOturumlari.Sum(o => o.SureDakika);
            var enCokOdaklanilanlar = odakOturumlari
                .GroupBy(o => o.Gorev != null ? o.Gorev.Baslik : "Serbest Odak")
                .Select(g => new GorevOdakOzet
                {
                    GorevBaslik = g.Key,
                    ToplamDakika = g.Sum(x => x.SureDakika),
                    OturumSayisi = g.Count()
                })
                .OrderByDescending(x => x.ToplamDakika)
                .Take(5)
                .ToList();

            // Alışkanlık uyumu (son 7 gün)
            var aktifAliskanliklar = await _context.Aliskanliklar
                .AsNoTracking()
                .Include(a => a.Kayitlar)
                .Where(a => a.KullaniciId == kullaniciId && a.Durum == 1)
                .ToListAsync();

            int hedefTamamlama = aktifAliskanliklar.Count * 7;
            int gerceklesenTamamlama = aktifAliskanliklar
                .SelectMany(a => a.Kayitlar)
                .Count(k => k.TamamlandiMi && k.Tarih.Date >= baslangic && k.Tarih.Date <= bitis);

            int aliskanlikYuzde = hedefTamamlama > 0
                ? (int)Math.Round((double)gerceklesenTamamlama * 100 / hedefTamamlama)
                : 0;

            // Harcamalar (son 7 gün — sadece giderler)
            var harcamalar = await _context.Harcamalar
                .AsNoTracking()
                .Include(h => h.Kategori)
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1 && h.IslemTuru != "Gelir" && h.Tarih >= baslangic && h.Tarih < aralikSonu)
                .ToListAsync();

            var toplamHarcama = harcamalar.Sum(h => h.Tutar);
            var kategoriDagilimi = harcamalar
                .GroupBy(h => h.Kategori?.KategoriAdi ?? "Genel")
                .Select(g =>
                {
                    var tutar = g.Sum(x => x.Tutar);
                    return new KategoriHarcamaOzet
                    {
                        KategoriAdi = g.Key,
                        Tutar = tutar,
                        Yuzde = toplamHarcama > 0 ? (int)Math.Round(tutar * 100m / toplamHarcama) : 0
                    };
                })
                .OrderByDescending(x => x.Tutar)
                .ToList();

            // V4: Gerçek SQL verilerinden kişisel Mizan İçgörüleri
            var icgoruler = new List<string>();
            var tr = new System.Globalization.CultureInfo("tr-TR");

            var tumOdaklar = await _context.OdakOturumlari
                .AsNoTracking()
                .Where(o => o.KullaniciId == kullaniciId)
                .ToListAsync();

            if (tumOdaklar.Count > 0)
            {
                var enVerimliBlok = tumOdaklar
                    .GroupBy(o => (o.BaslangicZamani.Hour / 3) * 3)
                    .OrderByDescending(g => g.Sum(x => x.SureDakika))
                    .First();
                int basSaat = enVerimliBlok.Key;
                int bitSaat = (basSaat + 3) % 24;
                icgoruler.Add($"En verimli odak aralığın: {basSaat:00}:00 – {bitSaat:00}:00 ({enVerimliBlok.Sum(x => x.SureDakika)} dk toplam odak).");
            }

            var tumGiderler = await _context.Harcamalar
                .AsNoTracking()
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1 && h.IslemTuru != "Gelir")
                .Select(h => new { h.Tarih, h.Tutar })
                .ToListAsync();

            if (tumGiderler.Count > 0)
            {
                var enCokHarcananGun = tumGiderler
                    .GroupBy(h => h.Tarih.DayOfWeek)
                    .OrderByDescending(g => g.Sum(x => x.Tutar))
                    .First();
                var gunAdi = tr.DateTimeFormat.GetDayName(enCokHarcananGun.Key);
                gunAdi = char.ToUpper(gunAdi[0], tr) + gunAdi[1..];
                icgoruler.Add($"En fazla harcamayı genellikle {gunAdi} günleri yapıyorsun.");
            }

            var kapanislar = await _context.GunSonuOzetleri
                .AsNoTracking()
                .Where(g => g.KullaniciId == kullaniciId)
                .ToListAsync();

            int gunlukOrtalamaOdak = (int)Math.Round(toplamOdak / 7.0);
            if (kapanislar.Count > 0)
            {
                var baskinMod = kapanislar
                    .GroupBy(k => k.Mod)
                    .OrderByDescending(g => g.Count())
                    .First().Key;
                icgoruler.Add($"En sık seçtiğin gün sonu modu: \"{baskinMod}\" · Son 7 günde günlük ortalama {gunlukOrtalamaOdak} dk odaklandın.");
            }
            else if (toplamOdak > 0)
            {
                icgoruler.Add($"Son 7 günde günlük ortalama {gunlukOrtalamaOdak} dk derin odak süresi yakaladın.");
            }

            if (icgoruler.Count == 0)
            {
                icgoruler.Add("Odak oturumları, harcamalar ve gün sonu kapanışları biriktikçe Mizan burada sana özel kişisel desenler çıkaracak.");
            }

            var model = new HaftalikOzetViewModel
            {
                BaslangicTarihi = baslangic,
                BitisTarihi = bitis,
                ToplamGorevSayisi = toplamGorev,
                TamamlananGorevSayisi = tamamlananGorev,
                ToplamOdakDakika = toplamOdak,
                OdakOturumSayisi = odakOturumlari.Count,
                EnCokOdaklanilanGorevler = enCokOdaklanilanlar,
                AliskanlikUyumYuzdesi = aliskanlikYuzde,
                ToplamAliskanlikTamamlama = gerceklesenTamamlama,
                HedefAliskanlikTamamlama = hedefTamamlama,
                HaftalikToplamHarcama = toplamHarcama,
                HarcamaKategoriDagilimi = kategoriDagilimi,
                MizanIcgoruleri = icgoruler
            };

            return View(model);
        }
    }
}
