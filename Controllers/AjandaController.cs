using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models;
using Mizan.Models.ViewModels;
using Mizan.Services;

namespace Mizan.Controllers
{
    [Authorize]
    public class AjandaController : Controller
    {
        private readonly MizanDbContext _context;
        private readonly IAsistanService _asistanService;
        private readonly ITekrarEdenIslemService _tekrarService;

        public AjandaController(
            MizanDbContext context,
            IAsistanService asistanService,
            ITekrarEdenIslemService tekrarService)
        {
            _context = context;
            _asistanService = asistanService;
            _tekrarService = tekrarService;
        }

        private int AktifKullaniciId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var kullaniciId = AktifKullaniciId;
            await _tekrarService.GünüGelenleriIsleAsync(kullaniciId);

            var simdi = DateTime.Now;
            var bugun = DateTime.Today;
            var yarin = bugun.AddDays(1);
            var ayBasi = new DateTime(simdi.Year, simdi.Month, 1);
            var sonrakiAyBasi = ayBasi.AddMonths(1);

            var onemliGunler = await _context.OnemliGunler
                .AsNoTracking()
                .Where(o => o.KullaniciId == kullaniciId && o.Durum == 1 && o.HedefTarih >= bugun)
                .OrderByDescending(o => o.SabitlendiMi)
                .ThenBy(o => o.HedefTarih)
                .Take(6)
                .ToListAsync();

            var bugununKapanisi = await _context.GunSonuOzetleri
                .AsNoTracking()
                .FirstOrDefaultAsync(g => g.KullaniciId == kullaniciId && g.Tarih == bugun);

            var yerImleri = await _context.YerImleri
                .AsNoTracking()
                .Where(y => y.KullaniciId == kullaniciId && y.Durum == 1)
                .OrderBy(y => y.Sira)
                .ThenBy(y => y.Id)
                .ToListAsync();

            var aliskanliklar = await _context.Aliskanliklar
                .AsNoTracking()
                .Include(a => a.Kayitlar)
                .Where(a => a.KullaniciId == kullaniciId && a.Durum == 1)
                .OrderBy(a => a.Id)
                .ToListAsync();

            var bugununAliskanliklari = aliskanliklar.Select(a =>
            {
                var tamamlananGunler = a.Kayitlar
                    .Where(k => k.TamamlandiMi)
                    .Select(k => k.Tarih.Date)
                    .ToHashSet();

                return new AliskanlikBugunDto
                {
                    Id = a.Id,
                    Ad = a.Ad,
                    Ikon = a.Ikon,
                    BugunTamamlandi = tamamlananGunler.Contains(bugun),
                    GuncelSeri = AliskanlikController.SeriHesapla(tamamlananGunler, bugun)
                };
            }).ToList();

            var sabitNotlar = await _context.Notlar
                .AsNoTracking()
                .Include(n => n.Kategori)
                .Where(n => n.KullaniciId == kullaniciId && n.Durum == 1)
                .OrderByDescending(n => n.SabitlendiMi)
                .ThenByDescending(n => n.GuncellemeTarihi)
                .Take(2)
                .ToListAsync();

            var bugunkuGorevler = await _context.Gorevler
                .AsNoTracking()
                .Include(g => g.Kategori)
                .Include(g => g.NotKaydi)
                .Include(g => g.AltGorevler)
                .Where(g => g.KullaniciId == kullaniciId && g.Durum == 1)
                .OrderBy(g => g.TamamlandiMi)
                .ThenBy(g => g.SonTarih ?? DateTime.MaxValue)
                .Take(8)
                .ToListAsync();

            var sonHarcamalar = await _context.Harcamalar
                .AsNoTracking()
                .Include(h => h.Kategori)
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1)
                .OrderByDescending(h => h.Tarih)
                .ThenByDescending(h => h.Id)
                .Take(5)
                .ToListAsync();

            var sonMesajlar = await _context.AjandaMesajlari
                .AsNoTracking()
                .Where(m => m.KullaniciId == kullaniciId)
                .OrderByDescending(m => m.Tarih)
                .Take(6)
                .OrderBy(m => m.Tarih)
                .ToListAsync();

            var bekleyenGorevSayisi = await _context.Gorevler
                .AsNoTracking()
                .CountAsync(g => g.KullaniciId == kullaniciId && g.Durum == 1 && !g.TamamlandiMi);

            var aylikToplam = await _context.Harcamalar
                .AsNoTracking()
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1 && h.Tarih >= ayBasi && h.Tarih < sonrakiAyBasi)
                .SumAsync(h => (decimal?)h.Tutar) ?? 0m;

            var bugunkuOdakDakika = await _context.OdakOturumlari
                .AsNoTracking()
                .Where(o => o.KullaniciId == kullaniciId && o.BaslangicZamani >= bugun && o.BaslangicZamani < yarin)
                .SumAsync(o => (int?)o.SureDakika) ?? 0;

            var model = new AjandaIndexViewModel
            {
                Bugun = bugun,
                KullaniciAdSoyad = User.FindFirstValue("AdSoyad") ?? User.Identity?.Name ?? "Kullanıcı",
                BugununAliskanliklari = bugununAliskanliklari,
                OnemliGunler = onemliGunler,
                YerImleri = yerImleri,
                BugununKapanisi = bugununKapanisi,
                SabitNotlar = sabitNotlar,
                BugunkuGorevler = bugunkuGorevler,
                SonHarcamalar = sonHarcamalar,
                SonMesajlar = sonMesajlar,
                BekleyenGorevSayisi = bekleyenGorevSayisi,
                AylikToplamHarcama = aylikToplam,
                BugunkuOdakDakika = bugunkuOdakDakika
            };

            return View(model);
        }

        [HttpGet]
        public async Task<JsonResult> HizliAra(string? q)
        {
            var kullaniciId = AktifKullaniciId;
            var aranan = (q ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(aranan))
            {
                return Json(new { notlar = Array.Empty<object>(), gorevler = Array.Empty<object>(), harcamalar = Array.Empty<object>() });
            }

            var notlar = await _context.Notlar
                .AsNoTracking()
                .Where(n => n.KullaniciId == kullaniciId && n.Durum == 1 &&
                    (n.Baslik.Contains(aranan) || (n.Icerik != null && n.Icerik.Contains(aranan))))
                .OrderByDescending(n => n.GuncellemeTarihi)
                .Take(5)
                .Select(n => new
                {
                    id = n.Id,
                    baslik = n.Baslik,
                    url = $"/Not/Duzenle/{n.Id}",
                    altBilgi = "Not"
                })
                .ToListAsync();

            var gorevler = await _context.Gorevler
                .AsNoTracking()
                .Where(g => g.KullaniciId == kullaniciId && g.Durum == 1 &&
                    (g.Baslik.Contains(aranan) || (g.Aciklama != null && g.Aciklama.Contains(aranan))))
                .OrderBy(g => g.TamamlandiMi)
                .Take(5)
                .Select(g => new
                {
                    id = g.Id,
                    baslik = g.Baslik,
                    url = $"/Gorev/Duzenle/{g.Id}",
                    altBilgi = g.TamamlandiMi ? "Görev · Tamamlandı" : "Görev · Aktif"
                })
                .ToListAsync();

            var harcamalar = await _context.Harcamalar
                .AsNoTracking()
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1 && h.Baslik.Contains(aranan))
                .OrderByDescending(h => h.Tarih)
                .Take(5)
                .Select(h => new
                {
                    id = h.Id,
                    baslik = h.Baslik,
                    url = $"/Harcama/Duzenle/{h.Id}",
                    altBilgi = $"{h.Tutar:N2} ₺"
                })
                .ToListAsync();

            return Json(new { notlar, gorevler, harcamalar });
        }

        [HttpPost]
        public async Task<JsonResult> AsistanaSor([FromBody] AsistanSoruRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Mesaj))
            {
                return Json(new { success = false, message = "Lütfen bir mesaj yazın." });
            }

            var kullaniciId = AktifKullaniciId;
            var mesajMetni = request.Mesaj.Trim();

            // Kullanıcı mesajını kaydet
            _context.AjandaMesajlari.Add(new AjandaMesaji
            {
                Icerik = mesajMetni,
                Gonderen = "Kullanici",
                Tarih = DateTime.Now,
                KullaniciId = kullaniciId
            });

            // Asistan servisi ile analiz et
            var yanit = await _asistanService.MesajAnalizEtAsync(mesajMetni);

            // Asistan cevabını kaydet
            _context.AjandaMesajlari.Add(new AjandaMesaji
            {
                Icerik = yanit.YanitMetni,
                Gonderen = "Asistan",
                Tarih = DateTime.Now.AddMilliseconds(50),
                KullaniciId = kullaniciId
            });

            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                yanitMetni = yanit.YanitMetni,
                onerilenHarcamalar = yanit.OnerilenHarcamalar,
                onerilenGorevler = yanit.OnerilenGorevler
            });
        }

        [HttpPost]
        public async Task<JsonResult> HizliHarcamaKaydet([FromBody] HizliHarcamaRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Baslik) || request.Tutar <= 0)
            {
                return Json(new { success = false, message = "Geçersiz işlem bilgisi." });
            }

            var kullaniciId = AktifKullaniciId;
            var islemTuru = request.IslemTuru == "Gelir" ? "Gelir" : "Gider";
            var kategoriTuru = islemTuru == "Gelir" ? "Gelir" : "Harcama";

            int? kategoriId = null;
            if (!string.IsNullOrWhiteSpace(request.TahminiKategori))
            {
                var kategori = await _context.Kategoriler
                    .FirstOrDefaultAsync(k => k.Tur == kategoriTuru && k.Durum == 1 && k.KategoriAdi == request.TahminiKategori);
                kategori ??= await _context.Kategoriler
                    .FirstOrDefaultAsync(k => k.Tur == kategoriTuru && k.Durum == 1);
                kategoriId = kategori?.Id;
            }

            var harcama = new Harcama
            {
                Baslik = request.Baslik.Trim(),
                Tutar = request.Tutar,
                IslemTuru = islemTuru,
                Tarih = request.Tarih ?? DateTime.Today,
                KategoriId = kategoriId,
                KullaniciId = kullaniciId,
                Durum = 1
            };

            _context.Harcamalar.Add(harcama);
            await _context.SaveChangesAsync();

            var simdi = DateTime.Now;
            var ayBasi = new DateTime(simdi.Year, simdi.Month, 1);
            var sonrakiAyBasi = ayBasi.AddMonths(1);

            var buAyKayitlar = await _context.Harcamalar
                .AsNoTracking()
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1 && h.Tarih >= ayBasi && h.Tarih < sonrakiAyBasi)
                .Select(h => new { h.IslemTuru, h.Tutar })
                .ToListAsync();

            var netBakiye = buAyKayitlar.Where(x => x.IslemTuru == "Gelir").Sum(x => x.Tutar)
                          - buAyKayitlar.Where(x => x.IslemTuru != "Gelir").Sum(x => x.Tutar);

            var kategoriAdi = kategoriId.HasValue
                ? (await _context.Kategoriler.FindAsync(kategoriId.Value))?.KategoriAdi
                : null;

            return Json(new
            {
                success = true,
                id = harcama.Id,
                baslik = harcama.Baslik,
                tutar = harcama.Tutar,
                islemTuru = harcama.IslemTuru,
                tarih = harcama.Tarih.ToString("dd MMM"),
                kategoriAdi = kategoriAdi ?? "Genel",
                netBakiye
            });
        }

        [HttpPost]
        public async Task<JsonResult> GunuKapat([FromBody] GunuKapatRequest request)
        {
            var kullaniciId = AktifKullaniciId;
            var bugun = DateTime.Today;
            var yarin = bugun.AddDays(1);
            int ertelenenSayi = 0;

            if (request.YarinaAktar)
            {
                var tamamlanmayanlar = await _context.Gorevler
                    .Where(g => g.KullaniciId == kullaniciId && g.Durum == 1 && !g.TamamlandiMi && g.SonTarih != null && g.SonTarih.Value.Date <= bugun)
                    .ToListAsync();

                foreach (var g in tamamlanmayanlar)
                {
                    g.SonTarih = yarin;
                    ertelenenSayi++;
                }
            }

            var mod = request.Mod is "Verimli" or "Sakin" or "Yorgun" or "Daginik" ? request.Mod : "Sakin";
            var mevcut = await _context.GunSonuOzetleri
                .FirstOrDefaultAsync(o => o.KullaniciId == kullaniciId && o.Tarih == bugun);

            if (mevcut == null)
            {
                _context.GunSonuOzetleri.Add(new GunSonuOzeti
                {
                    Tarih = bugun,
                    Mod = mod,
                    GunSonuNotu = string.IsNullOrWhiteSpace(request.GunSonuNotu) ? null : request.GunSonuNotu.Trim(),
                    ErtelenenGorevSayisi = ertelenenSayi,
                    KullaniciId = kullaniciId
                });
            }
            else
            {
                mevcut.Mod = mod;
                mevcut.GunSonuNotu = string.IsNullOrWhiteSpace(request.GunSonuNotu) ? null : request.GunSonuNotu.Trim();
                mevcut.ErtelenenGorevSayisi += ertelenenSayi;
            }

            await _context.SaveChangesAsync();

            var kapanisMesaji = ertelenenSayi > 0
                ? $"Günü kapattın. {ertelenenSayi} görev yarına aktarıldı — şimdi zihnini dinlendirebilirsin."
                : "Günü kapattın. Bugün elinden geleni yaptın — şimdi dinlenme zamanı.";

            return Json(new { success = true, mesaj = kapanisMesaji, ertelenenSayi, mod });
        }

        [HttpPost]
        public async Task<JsonResult> OnemliGunEkle([FromBody] OnemliGunRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Baslik))
                return Json(new { success = false, message = "Başlık zorunludur." });

            var gun = new OnemliGun
            {
                Baslik = request.Baslik.Trim(),
                HedefTarih = request.HedefTarih.Date,
                Aciklama = string.IsNullOrWhiteSpace(request.Aciklama) ? null : request.Aciklama.Trim(),
                SabitlendiMi = true,
                Durum = 1,
                KullaniciId = AktifKullaniciId
            };

            _context.OnemliGunler.Add(gun);
            await _context.SaveChangesAsync();

            var kalanGun = (gun.HedefTarih - DateTime.Today).Days;
            return Json(new
            {
                success = true,
                id = gun.Id,
                baslik = gun.Baslik,
                kalanGun,
                tarih = gun.HedefTarih.ToString("dd MMM yyyy")
            });
        }

        [HttpPost]
        public async Task<JsonResult> OnemliGunSil(int id)
        {
            var gun = await _context.OnemliGunler
                .FirstOrDefaultAsync(o => o.Id == id && o.KullaniciId == AktifKullaniciId && o.Durum == 1);

            if (gun == null) return Json(new { success = false });

            gun.Durum = 0;
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }

        [HttpPost]
        public async Task<JsonResult> HizliGorevKaydet([FromBody] HizliGorevRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Baslik))
            {
                return Json(new { success = false, message = "Geçersiz görev bilgisi." });
            }

            var kullaniciId = AktifKullaniciId;
            var varsayilanKategori = await _context.Kategoriler
                .FirstOrDefaultAsync(k => k.Tur == "Gorev" && k.Durum == 1);

            var gorev = new Gorev
            {
                Baslik = request.Baslik.Trim(),
                SonTarih = request.TahminiSonTarih ?? DateTime.Today,
                Oncelik = string.IsNullOrWhiteSpace(request.Oncelik) ? "Orta" : request.Oncelik,
                TamamlandiMi = false,
                Durum = 1,
                KategoriId = varsayilanKategori?.Id,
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
                sonTarih = gorev.SonTarih?.ToString("dd MMM") ?? "",
                bekleyenSayisi
            });
        }
    }

    public class AsistanSoruRequest
    {
        public string Mesaj { get; set; } = string.Empty;
    }

    public class HizliHarcamaRequest
    {
        public string Baslik { get; set; } = string.Empty;
        public decimal Tutar { get; set; }
        public string? IslemTuru { get; set; }
        public string? TahminiKategori { get; set; }
        public DateTime? Tarih { get; set; }
    }

    public class GunuKapatRequest
    {
        public bool YarinaAktar { get; set; } = true;
        public string Mod { get; set; } = "Sakin";
        public string? GunSonuNotu { get; set; }
    }

    public class OnemliGunRequest
    {
        public string Baslik { get; set; } = string.Empty;
        public DateTime HedefTarih { get; set; }
        public string? Aciklama { get; set; }
    }

    public class HizliGorevRequest
    {
        public string Baslik { get; set; } = string.Empty;
        public DateTime? TahminiSonTarih { get; set; }
        public string? Oncelik { get; set; }
    }
}
