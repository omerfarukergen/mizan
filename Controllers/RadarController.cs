using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models;
using Mizan.Models.ViewModels;
using Mizan.Services;

namespace Mizan.Controllers
{
    public class RadarController : MizanBaseController
    {
        /// <summary>Listede bayrakla gösterilen haberlerin en düşük puanı.</summary>
        public const int OnemliPuan = 8;

        private readonly MizanDbContext _context;
        private readonly RadarTaramaKoordinatorService _koordinator;

        public RadarController(
            MizanDbContext context,
            RadarTaramaKoordinatorService koordinator)
        {
            _context = context;
            _koordinator = koordinator;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? kategori, string? ara, int sayfa = 1)
        {
            var kullaniciId = AktifKullaniciId;
            ara = string.IsNullOrWhiteSpace(ara) ? null : ara.Trim();
            var haberler = _context.RadarOgeleri.AsNoTracking().Where(r => r.KullaniciId == kullaniciId);

            var sayilar = await haberler
                .GroupBy(r => new { r.Kategori, r.KaydedildiMi, r.OkunduMu, Onemli = r.OnemPuani >= OnemliPuan, Ozel = r.Kategori == "Ozel" || r.IlgiAlaniId != null })
                .Select(g => new { g.Key, Sayi = g.Count() })
                .ToListAsync();

            haberler = kategori switch
            {
                "Okunmamis" => haberler.Where(r => !r.OkunduMu),
                "Onemli" => haberler.Where(r => r.OnemPuani >= OnemliPuan),
                "Dunya" or "Finans" => haberler.Where(r => r.Kategori == kategori),
                "SertifikaEgitim" => haberler.Where(r => r.Kategori == "Sertifika" || r.Kategori == "Egitim"),
                "Ozel" => haberler.Where(r => r.Kategori == "Ozel" || r.IlgiAlaniId != null),
                "Kaydedilenler" => haberler.Where(r => r.KaydedildiMi),
                _ => haberler
            };
            if (ara != null)
            {
                haberler = haberler.Where(r =>
                    r.Baslik.Contains(ara) ||
                    (r.Ozet != null && r.Ozet.Contains(ara)) ||
                    (r.Kaynak != null && r.Kaynak.Contains(ara)) ||
                    (r.NedenOnemli != null && r.NedenOnemli.Contains(ara)));
            }

            const int sayfaBoyutu = 30;
            var toplamSayfa = Math.Max(1, (int)Math.Ceiling(await haberler.CountAsync() / (double)sayfaBoyutu));
            sayfa = Math.Clamp(sayfa, 1, toplamSayfa);

            return View(new RadarViewModel
            {
                // Günler yeniden eskiye, her günün önemlisi başta
                Haberler = await haberler
                    .Include(r => r.IlgiAlani)
                    .OrderByDescending(r => r.YayinTarihi.Date)
                    .ThenByDescending(r => r.OnemPuani)
                    .ThenByDescending(r => r.YayinTarihi)
                    .ThenByDescending(r => r.Id)
                    .Skip((sayfa - 1) * sayfaBoyutu)
                    .Take(sayfaBoyutu)
                    .ToListAsync(),
                SonTarama = await _context.Kullanicilar.Where(k => k.Id == kullaniciId).Select(k => k.SonRadarTaramaTarihi).FirstOrDefaultAsync(),
                Kategori = kategori,
                Ara = ara,
                Sayfa = sayfa,
                ToplamSayfa = toplamSayfa,
                Sayilar = new()
                {
                    [""] = sayilar.Sum(s => s.Sayi),
                    ["Okunmamis"] = sayilar.Where(s => !s.Key.OkunduMu).Sum(s => s.Sayi),
                    ["Onemli"] = sayilar.Where(s => s.Key.Onemli).Sum(s => s.Sayi),
                    ["Kaydedilenler"] = sayilar.Where(s => s.Key.KaydedildiMi).Sum(s => s.Sayi),
                    ["Dunya"] = sayilar.Where(s => s.Key.Kategori == "Dunya").Sum(s => s.Sayi),
                    ["Finans"] = sayilar.Where(s => s.Key.Kategori == "Finans").Sum(s => s.Sayi),
                    ["SertifikaEgitim"] = sayilar.Where(s => s.Key.Kategori is "Sertifika" or "Egitim").Sum(s => s.Sayi),
                    ["Ozel"] = sayilar.Where(s => s.Key.Ozel).Sum(s => s.Sayi)
                }
            });
        }

        [HttpGet]
        public async Task<IActionResult> IlgiDallari()
        {
            var kullaniciId = AktifKullaniciId;
            await _koordinator.VarsayilanIlgiAlanlariniSaglaAsync(kullaniciId);
            return View(await _context.IlgiAlanlari
                .AsNoTracking()
                .Where(i => i.KullaniciId == kullaniciId)
                .OrderBy(i => i.Ad)
                .ToListAsync());
        }

        [HttpGet]
        public async Task<IActionResult> Bulten()
        {
            var k = await _context.Kullanicilar.AsNoTracking().SingleAsync(k => k.Id == AktifKullaniciId);
            static TimeOnly Saat(string? yazi, int saat, int dakika) =>
                TimeOnly.TryParseExact(yazi, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var s) ? s : new(saat, dakika);

            return View(new BultenViewModel
            {
                RadarMailAktif = k.RadarMailAktif,
                RadarSabahAktif = k.RadarSabahAktif,
                RadarSabahSaat = Saat(k.RadarSabahSaat, 8, 30),
                RadarOgleAktif = k.RadarOgleAktif,
                RadarOgleSaat = Saat(k.RadarOgleSaat, 13, 0),
                RadarAksamAktif = k.RadarAksamAktif,
                RadarAksamSaat = Saat(k.RadarAksamSaat, 19, 30),
                RadarKritikMailAktif = k.RadarKritikMailAktif,
                RadarKritikEsik = k.RadarKritikEsik,
                KritikMailBeklemeDakika = k.KritikMailBeklemeDakika,
                RadarGlobalKaynakAktif = k.RadarGlobalKaynakAktif,
                Email = k.Email,
                SonBulten = k.SonRadarBultenTarihi
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Bulten(BultenViewModel model)
        {
            var k = await _context.Kullanicilar.SingleAsync(k => k.Id == AktifKullaniciId);
            if (!ModelState.IsValid)
            {
                model.Email = k.Email;
                model.SonBulten = k.SonRadarBultenTarihi;
                return View(model);
            }

            static string Saat(TimeOnly saat) => saat.ToString("HH:mm", CultureInfo.InvariantCulture);
            k.RadarMailAktif = model.RadarMailAktif;
            k.RadarSabahAktif = model.RadarSabahAktif;
            k.RadarSabahSaat = k.RadarBultenSaati = Saat(model.RadarSabahSaat);
            k.RadarOgleAktif = model.RadarOgleAktif;
            k.RadarOgleSaat = Saat(model.RadarOgleSaat);
            k.RadarAksamAktif = model.RadarAksamAktif;
            k.RadarAksamSaat = Saat(model.RadarAksamSaat);
            k.RadarKritikMailAktif = model.RadarKritikMailAktif;
            k.RadarKritikEsik = model.RadarKritikEsik;
            k.KritikMailBeklemeDakika = model.KritikMailBeklemeDakika;
            k.RadarGlobalKaynakAktif = model.RadarGlobalKaynakAktif;
            await _context.SaveChangesAsync();

            TempData["Mesaj"] = "Bülten ayarları kaydedildi.";
            return RedirectToAction(nameof(Bulten));
        }

        [HttpPost]
        public async Task<JsonResult> SimdiTara(CancellationToken cancellationToken)
        {
            var sonuc = await _koordinator.KullaniciIcinTaraAsync(
                AktifKullaniciId,
                manuelMi: true,
                kritikMailGonder: true,
                cancellationToken: cancellationToken);

            return Json(new
            {
                success = sonuc.Basarili,
                beklemeAktif = sonuc.BeklemeSuresiAktif,
                yeniSayisi = sonuc.YeniEklenenSayisi,
                message = sonuc.Mesaj
            });
        }

        [HttpPost]
        public async Task<JsonResult> TestBultenGonder(CancellationToken cancellationToken)
        {
            var (basarili, mesaj, ogeSayisi) = await _koordinator.GunlukBultenGonderAsync(
                AktifKullaniciId,
                testModu: true,
                slotAdi: null,
                cancellationToken: cancellationToken);

            return Json(new { success = basarili, message = mesaj, ogeSayisi });
        }

        [HttpPost]
        public async Task<JsonResult> OkunduToggle(int id)
        {
            var kullaniciId = AktifKullaniciId;
            var oge = await _context.RadarOgeleri
                .FirstOrDefaultAsync(r => r.Id == id && r.KullaniciId == kullaniciId);

            if (oge == null)
                return Json(new { success = false, message = "Haber bulunamadı." });

            oge.OkunduMu = !oge.OkunduMu;
            await _context.SaveChangesAsync();

            var okunmamisSayisi = await _context.RadarOgeleri
                .AsNoTracking()
                .CountAsync(r => r.KullaniciId == kullaniciId && !r.OkunduMu);

            return Json(new { success = true, okunduMu = oge.OkunduMu, okunmamisSayisi });
        }

        [HttpPost]
        public async Task<JsonResult> KaydetToggle(int id)
        {
            var kullaniciId = AktifKullaniciId;
            var oge = await _context.RadarOgeleri
                .FirstOrDefaultAsync(r => r.Id == id && r.KullaniciId == kullaniciId);

            if (oge == null)
                return Json(new { success = false, message = "Haber bulunamadı." });

            oge.KaydedildiMi = !oge.KaydedildiMi;
            await _context.SaveChangesAsync();

            var kaydedilenSayisi = await _context.RadarOgeleri
                .AsNoTracking()
                .CountAsync(r => r.KullaniciId == kullaniciId && r.KaydedildiMi);

            return Json(new { success = true, kaydedildiMi = oge.KaydedildiMi, kaydedilenSayisi });
        }

        [HttpPost]
        public async Task<JsonResult> TumunuOkunduYap()
        {
            var kullaniciId = AktifKullaniciId;
            var okunmamislar = await _context.RadarOgeleri
                .Where(r => r.KullaniciId == kullaniciId && !r.OkunduMu)
                .ToListAsync();

            foreach (var item in okunmamislar)
            {
                item.OkunduMu = true;
            }
            await _context.SaveChangesAsync();

            return Json(new { success = true, adet = okunmamislar.Count, message = "Bütün haberler okundu sayıldı." });
        }

        [HttpPost]
        public async Task<JsonResult> GoreveEkle(int id)
        {
            var kullaniciId = AktifKullaniciId;
            var oge = await _context.RadarOgeleri
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == id && r.KullaniciId == kullaniciId);

            if (oge == null)
                return Json(new { success = false, message = "Haber bulunamadı." });

            var aciklamaSb = new StringBuilder();
            if (RadarMetni.Ozet(oge.Baslik, oge.Ozet, oge.Kaynak) is { } ozet)
                aciklamaSb.AppendLine(ozet);
            if (!string.IsNullOrWhiteSpace(oge.NedenOnemli))
                aciklamaSb.AppendLine($"Not: {oge.NedenOnemli}");
            aciklamaSb.Append($"Kaynak ({RadarMetni.Kaynak(oge.Kaynak) ?? "Radar"}): {oge.Link}");

            var aciklama = aciklamaSb.ToString();
            if (aciklama.Length > 990) aciklama = aciklama[..989] + "…";

            var baslik = oge.Baslik.Length > 195 ? oge.Baslik[..194] + "…" : oge.Baslik;

            var gorev = new Gorev
            {
                Baslik = baslik,
                Aciklama = aciklama,
                SonTarih = oge.SonTarihTahmini,
                Oncelik = oge.OnemPuani >= 8 ? "Yuksek" : "Orta",
                TamamlandiMi = false,
                MailGonderildiMi = false,
                Durum = 1,
                KullaniciId = kullaniciId
            };

            _context.Gorevler.Add(gorev);
            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                gorevId = gorev.Id,
                message = oge.SonTarihTahmini.HasValue
                    ? $"Görevlere eklendi, son tarihi {oge.SonTarihTahmini.Value.ToString("d MMMM", BicimHelper.Tr)}."
                    : "Görevlere eklendi."
            });
        }

        [HttpPost]
        public async Task<JsonResult> NotaAt(int id)
        {
            var kullaniciId = AktifKullaniciId;
            var oge = await _context.RadarOgeleri
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == id && r.KullaniciId == kullaniciId);

            if (oge == null)
                return Json(new { success = false, message = "Haber bulunamadı." });

            var sb = new StringBuilder();
            if (RadarMetni.Ozet(oge.Baslik, oge.Ozet, oge.Kaynak) is { } ozet)
            {
                sb.AppendLine(ozet);
                sb.AppendLine();
            }
            if (!string.IsNullOrWhiteSpace(oge.NedenOnemli))
            {
                sb.AppendLine($"**Neden Önemli:** {oge.NedenOnemli}");
            }
            sb.AppendLine($"**Kaynak:** {RadarMetni.Kaynak(oge.Kaynak) ?? "Mizan Radar"}");
            sb.AppendLine($"**Önem Puanı:** {oge.OnemPuani}/10");
            if (oge.SonTarihTahmini.HasValue)
            {
                sb.AppendLine($"**Tahmini Son Tarih:** {oge.SonTarihTahmini.Value:dd.MM.yyyy}");
            }
            sb.AppendLine($"**Bağlantı:** {oge.Link}");

            var baslik = oge.Baslik.Length > 195 ? oge.Baslik[..194] + "…" : oge.Baslik;
            var simdi = DateTime.Now;

            var notKaydi = new NotKaydi
            {
                Baslik = baslik,
                Icerik = sb.ToString().Trim(),
                OlusturmaTarihi = simdi,
                GuncellemeTarihi = simdi,
                SabitlendiMi = false,
                Durum = 1,
                KullaniciId = kullaniciId
            };

            _context.Notlar.Add(notKaydi);
            await _context.SaveChangesAsync();

            return Json(new { success = true, notId = notKaydi.Id, message = "Notlara eklendi." });
        }

        [HttpPost]
        public async Task<JsonResult> YerImineAt(int id)
        {
            var kullaniciId = AktifKullaniciId;
            var oge = await _context.RadarOgeleri
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == id && r.KullaniciId == kullaniciId);

            if (oge == null)
                return Json(new { success = false, message = "Haber bulunamadı." });

            var linkKisalt = oge.Link.Length > 495 ? oge.Link[..495] : oge.Link;
            var mevcutVar = await _context.YerImleri
                .AsNoTracking()
                .AnyAsync(y => y.KullaniciId == kullaniciId && y.Durum == 1 && y.Url == linkKisalt);

            if (mevcutVar)
                return Json(new { success = true, message = "Bu link zaten ekli." });

            var baslik = oge.Baslik.Length > 76 ? oge.Baslik[..75] + "…" : oge.Baslik;
            var ikon = oge.Kategori switch
            {
                "Finans" => "💹",
                "Sertifika" or "Egitim" => "🎓",
                "Dunya" => "🌍",
                _ => "📡"
            };

            var sonSira = await _context.YerImleri
                .Where(y => y.KullaniciId == kullaniciId && y.Durum == 1)
                .MaxAsync(y => (int?)y.Sira) ?? 0;

            var yerImi = new YerImi
            {
                Baslik = baslik,
                Url = linkKisalt,
                Ikon = ikon,
                Sira = sonSira + 1,
                Durum = 1,
                KullaniciId = kullaniciId
            };

            _context.YerImleri.Add(yerImi);
            await _context.SaveChangesAsync();

            return Json(new { success = true, yerImiId = yerImi.Id, message = "Linklerine eklendi. Ara’dan açabilirsin." });
        }

        [HttpPost]
        public async Task<JsonResult> IlgiAlaniEkle([FromBody] IlgiAlaniEkleDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Ad))
                return Json(new { success = false, message = "İlgi dalının adını yaz." });

            var kullaniciId = AktifKullaniciId;
            var ad = dto.Ad.Trim();
            if (ad.Length > 100) ad = ad[..100];

            var dil = string.Equals(dto.DilTercihi, "TR", StringComparison.OrdinalIgnoreCase) ? "TR" : "TR+EN";

            var anahtar = string.IsNullOrWhiteSpace(dto.AnahtarKelimeler) ? null : dto.AnahtarKelimeler.Trim();
            if (anahtar != null && anahtar.Length > 400) anahtar = anahtar[..400];

            var yeni = new IlgiAlani
            {
                Ad = ad,
                AnahtarKelimeler = anahtar,
                DilTercihi = dil,
                Durum = 1,
                KullaniciId = kullaniciId
            };

            _context.IlgiAlanlari.Add(yeni);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = $"“{yeni.Ad}” eklendi." });
        }

        [HttpPost]
        public async Task<JsonResult> IlgiAlaniToggle(int id)
        {
            var kullaniciId = AktifKullaniciId;
            var ilgi = await _context.IlgiAlanlari
                .FirstOrDefaultAsync(i => i.Id == id && i.KullaniciId == kullaniciId);

            if (ilgi == null)
                return Json(new { success = false, message = "İlgi dalı bulunamadı." });

            ilgi.Durum = ilgi.Durum == 1 ? 0 : 1;
            await _context.SaveChangesAsync();

            return Json(new { success = true, durum = ilgi.Durum });
        }

        [HttpPost]
        public async Task<JsonResult> IlgiAlaniSil(int id)
        {
            var kullaniciId = AktifKullaniciId;
            var ilgi = await _context.IlgiAlanlari
                .FirstOrDefaultAsync(i => i.Id == id && i.KullaniciId == kullaniciId);

            if (ilgi == null)
                return Json(new { success = false, message = "İlgi dalı bulunamadı." });

            // SQL Server NoAction FK güvenliği: silmeden önce bağlı RadarOgeleri.IlgiAlaniId alanını null yap
            var bagliOgeler = await _context.RadarOgeleri
                .Where(r => r.KullaniciId == kullaniciId && r.IlgiAlaniId == id)
                .ToListAsync();

            if (bagliOgeler.Count > 0)
            {
                foreach (var oge in bagliOgeler)
                {
                    oge.IlgiAlaniId = null;
                }
                await _context.SaveChangesAsync();
            }

            _context.IlgiAlanlari.Remove(ilgi);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = $"“{ilgi.Ad}” silindi." });
        }

        public sealed class IlgiAlaniEkleDto
        {
            public string Ad { get; set; } = string.Empty;
            public string? AnahtarKelimeler { get; set; }
            public string? DilTercihi { get; set; }
        }
    }
}
