using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models;
using Mizan.Models.ViewModels;

namespace Mizan.Controllers
{
    public class TakvimController : MizanBaseController
    {
        private readonly MizanDbContext _context;

        public TakvimController(MizanDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? yil, int? ay)
        {
            var simdi = DateTime.Today;
            var hedefYil = yil ?? simdi.Year;
            var hedefAy = ay ?? simdi.Month;

            if (hedefAy < 1 || hedefAy > 12 || hedefYil < 1900 || hedefYil > 2200)
            {
                hedefYil = simdi.Year;
                hedefAy = simdi.Month;
            }

            var ayBasi = new DateTime(hedefYil, hedefAy, 1);
            var aySonu = ayBasi.AddMonths(1).AddDays(-1);

            // Pazartesi başlangıçlı takvim ızgarası
            int ilkGunOffset = ((int)ayBasi.DayOfWeek + 6) % 7;
            var gridBaslangic = ayBasi.AddDays(-ilkGunOffset);

            int sonGunOffset = 6 - (((int)aySonu.DayOfWeek + 6) % 7);
            var gridBitis = aySonu.AddDays(sonGunOffset);

            var kullaniciId = AktifKullaniciId;
            var aralikSonu = gridBitis.AddDays(1);

            var gorevGunleri = await _context.Gorevler
                .AsNoTracking()
                .Where(g => g.KullaniciId == kullaniciId && g.Durum == 1 && g.SonTarih != null && g.SonTarih >= gridBaslangic && g.SonTarih < aralikSonu)
                .Select(g => g.SonTarih!.Value.Date)
                .ToListAsync();

            var harcamaGunleri = await _context.Harcamalar
                .AsNoTracking()
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1 && h.Tarih >= gridBaslangic && h.Tarih < aralikSonu)
                .Select(h => h.Tarih.Date)
                .ToListAsync();

            var notGunleri = await _context.Notlar
                .AsNoTracking()
                .Where(n => n.KullaniciId == kullaniciId && n.Durum == 1 && n.GuncellemeTarihi >= gridBaslangic && n.GuncellemeTarihi < aralikSonu)
                .Select(n => n.GuncellemeTarihi.Date)
                .ToListAsync();

            var odakGunleri = await _context.OdakOturumlari
                .AsNoTracking()
                .Where(o => o.KullaniciId == kullaniciId && o.BaslangicZamani >= gridBaslangic && o.BaslangicZamani < aralikSonu)
                .Select(o => new { Gun = o.BaslangicZamani.Date, o.SureDakika })
                .ToListAsync();

            var onemliGunler = await _context.OnemliGunler
                .AsNoTracking()
                .Where(o => o.KullaniciId == kullaniciId && o.Durum == 1 && o.HedefTarih >= gridBaslangic && o.HedefTarih < aralikSonu)
                .ToListAsync();

            var tekrarEdenler = await _context.TekrarEdenIslemler
                .AsNoTracking()
                .Where(t => t.KullaniciId == kullaniciId && t.Durum == 1 && t.AktifMi && t.Periyot == "Aylik")
                .ToListAsync();

            var gorevMap = gorevGunleri.GroupBy(d => d).ToDictionary(g => g.Key, g => g.Count());
            var harcamaMap = harcamaGunleri.GroupBy(d => d).ToDictionary(g => g.Key, g => g.Count());
            var notMap = notGunleri.GroupBy(d => d).ToDictionary(g => g.Key, g => g.Count());
            var odakMap = odakGunleri.GroupBy(o => o.Gun).ToDictionary(g => g.Key, g => g.Sum(x => x.SureDakika));
            var onemliMap = onemliGunler.GroupBy(o => o.HedefTarih.Date).ToDictionary(g => g.Key, g => g.Select(x => x.Baslik).ToList());

            var gunler = new List<TakvimGunHucre>();
            for (var gun = gridBaslangic; gun <= gridBitis; gun = gun.AddDays(1))
            {
                int tekrarSayisi = tekrarEdenler.Count(t =>
                    Math.Min(Math.Clamp(t.IslemGunu, 1, 31), DateTime.DaysInMonth(gun.Year, gun.Month)) == gun.Day);

                gunler.Add(new TakvimGunHucre
                {
                    Tarih = gun,
                    BuAydaMi = gun.Month == hedefAy,
                    BugunMu = gun == simdi,
                    GorevSayisi = gorevMap.GetValueOrDefault(gun),
                    HarcamaSayisi = harcamaMap.GetValueOrDefault(gun),
                    NotSayisi = notMap.GetValueOrDefault(gun),
                    OdakDakika = odakMap.GetValueOrDefault(gun),
                    TekrarEdenSayisi = tekrarSayisi,
                    OnemliGunBasliklari = onemliMap.GetValueOrDefault(gun) ?? new List<string>()
                });
            }

            var gorevKategorileri = await _context.Kategoriler
                .AsNoTracking()
                .Where(k => k.Tur == "Gorev" && k.Durum == 1 && (k.KullaniciId == null || k.KullaniciId == kullaniciId))
                .OrderBy(k => k.KategoriAdi)
                .ToListAsync();

            var model = new TakvimAyViewModel
            {
                Yil = hedefYil,
                Ay = hedefAy,
                AyBasi = ayBasi,
                OncekiAy = ayBasi.AddMonths(-1),
                SonrakiAy = ayBasi.AddMonths(1),
                Gunler = gunler,
                GorevKategorileri = gorevKategorileri
            };

            return View(model);
        }

        [HttpGet]
        public async Task<JsonResult> GunDetay(DateTime tarih)
        {
            var kullaniciId = AktifKullaniciId;
            var gunBasi = tarih.Date;
            var gunSonu = gunBasi.AddDays(1);
            var tr = new CultureInfo("tr-TR");

            var gorevler = await _context.Gorevler
                .AsNoTracking()
                .Include(g => g.Kategori)
                .Where(g => g.KullaniciId == kullaniciId && g.Durum == 1 && g.SonTarih != null && g.SonTarih >= gunBasi && g.SonTarih < gunSonu)
                .OrderBy(g => g.TamamlandiMi)
                .Select(g => new
                {
                    id = g.Id,
                    baslik = g.Baslik,
                    oncelik = g.Oncelik,
                    tamamlandiMi = g.TamamlandiMi,
                    kategori = g.Kategori != null ? g.Kategori.KategoriAdi : "Genel"
                })
                .ToListAsync();

            var harcamalar = await _context.Harcamalar
                .AsNoTracking()
                .Include(h => h.Kategori)
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1 && h.Tarih >= gunBasi && h.Tarih < gunSonu)
                .Select(h => new
                {
                    id = h.Id,
                    baslik = h.Baslik,
                    tutar = h.Tutar,
                    islemTuru = h.IslemTuru,
                    ikon = !string.IsNullOrWhiteSpace(h.Ikon) ? h.Ikon : (h.Kategori != null && !string.IsNullOrWhiteSpace(h.Kategori.Ikon) ? h.Kategori.Ikon : "🏷️"),
                    kategori = h.Kategori != null ? h.Kategori.KategoriAdi : "Genel"
                })
                .ToListAsync();

            var notlar = await _context.Notlar
                .AsNoTracking()
                .Where(n => n.KullaniciId == kullaniciId && n.Durum == 1 && n.GuncellemeTarihi >= gunBasi && n.GuncellemeTarihi < gunSonu)
                .Select(n => new
                {
                    id = n.Id,
                    baslik = n.Baslik
                })
                .ToListAsync();

            var odakDakika = await _context.OdakOturumlari
                .AsNoTracking()
                .Where(o => o.KullaniciId == kullaniciId && o.BaslangicZamani >= gunBasi && o.BaslangicZamani < gunSonu)
                .SumAsync(o => (int?)o.SureDakika) ?? 0;

            var onemliGunler = await _context.OnemliGunler
                .AsNoTracking()
                .Where(o => o.KullaniciId == kullaniciId && o.Durum == 1 && o.HedefTarih >= gunBasi && o.HedefTarih < gunSonu)
                .Select(o => new { baslik = o.Baslik, aciklama = o.Aciklama })
                .ToListAsync();

            var ayinGunSayisi = DateTime.DaysInMonth(gunBasi.Year, gunBasi.Month);
            var tekrarEdenler = (await _context.TekrarEdenIslemler
                .AsNoTracking()
                .Where(t => t.KullaniciId == kullaniciId && t.Durum == 1 && t.AktifMi && t.Periyot == "Aylik")
                .ToListAsync())
                .Where(t => Math.Min(Math.Clamp(t.IslemGunu, 1, 31), ayinGunSayisi) == gunBasi.Day)
                .Select(t => new { baslik = t.Baslik, tutar = t.Tutar, islemTuru = t.IslemTuru })
                .ToList();

            return Json(new
            {
                success = true,
                tarihIso = gunBasi.ToString("yyyy-MM-dd"),
                tarihBaslik = gunBasi.ToString("d MMMM yyyy, dddd", tr),
                odakDakika,
                gorevler,
                harcamalar,
                notlar,
                onemliGunler,
                tekrarEdenler
            });
        }

        [HttpPost]
        public async Task<JsonResult> HizliGorevEkle([FromBody] TakvimGorevRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Baslik))
            {
                return Json(new { success = false, message = "Görev başlığı boş olamaz." });
            }

            var kullaniciId = AktifKullaniciId;
            var gorev = new Gorev
            {
                Baslik = request.Baslik.Trim(),
                SonTarih = request.Tarih.Date,
                Oncelik = string.IsNullOrWhiteSpace(request.Oncelik) ? "Orta" : request.Oncelik,
                KategoriId = await _context.KullanilabilirKategoriIdAsync(kullaniciId, request.KategoriId),
                TamamlandiMi = false,
                Durum = 1,
                KullaniciId = kullaniciId
            };

            _context.Gorevler.Add(gorev);
            await _context.SaveChangesAsync();

            var bekleyenSayisi = await _context.Gorevler
                .AsNoTracking()
                .CountAsync(g => g.KullaniciId == kullaniciId && g.Durum == 1 && !g.TamamlandiMi);

            return Json(new
            {
                success = true,
                id = gorev.Id,
                baslik = gorev.Baslik,
                oncelik = gorev.Oncelik,
                bekleyenSayisi
            });
        }
    }

    public class TakvimGorevRequest
    {
        public string Baslik { get; set; } = string.Empty;
        public DateTime Tarih { get; set; }
        public string? Oncelik { get; set; }
        public int? KategoriId { get; set; }
    }
}
