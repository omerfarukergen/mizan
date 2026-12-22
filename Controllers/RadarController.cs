using System.Globalization;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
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
        public async Task<IActionResult> Index(
            string? kategori,
            string? ara,
            int? minPuan,
            bool sadeceOkunmamis = false,
            string sirala = "onem",
            int sayfa = 1)
        {
            var kullaniciId = AktifKullaniciId;
            await _koordinator.VarsayilanIlgiAlanlariniSaglaAsync(kullaniciId);

            var kullanici = await _context.Kullanicilar
                .AsNoTracking()
                .FirstOrDefaultAsync(k => k.Id == kullaniciId);

            var ilgiAlanlari = await _context.IlgiAlanlari
                .AsNoTracking()
                .Where(i => i.KullaniciId == kullaniciId)
                .OrderByDescending(i => i.Durum)
                .ThenBy(i => i.Id)
                .ToListAsync();

            var bugun = DateTime.Today;
            var temelSorgu = _context.RadarOgeleri
                .AsNoTracking()
                .Where(r => r.KullaniciId == kullaniciId);

            // KPI Metrikleri
            var bugunEklenen = await temelSorgu.CountAsync(r => r.EklenmeTarihi >= bugun);
            var kritikFirsat = await temelSorgu.CountAsync(r => r.OnemPuani >= 8);
            var sertifikaEgitim = await temelSorgu.CountAsync(r => r.Kategori == "Sertifika" || r.Kategori == "Egitim");
            var okunmamisSayisi = await temelSorgu.CountAsync(r => !r.OkunduMu);
            var kaydedilenSayisi = await temelSorgu.CountAsync(r => r.KaydedildiMi);

            // Filtreli sorgu
            var sorgu = _context.RadarOgeleri
                .AsNoTracking()
                .Include(r => r.IlgiAlani)
                .Where(r => r.KullaniciId == kullaniciId);

            if (!string.IsNullOrWhiteSpace(kategori))
            {
                switch (kategori.Trim())
                {
                    case "Onemli":
                        sorgu = sorgu.Where(r => r.OnemPuani >= 8);
                        break;
                    case "Dunya":
                        sorgu = sorgu.Where(r => r.Kategori == "Dunya");
                        break;
                    case "Finans":
                        sorgu = sorgu.Where(r => r.Kategori == "Finans");
                        break;
                    case "SertifikaEgitim":
                        sorgu = sorgu.Where(r => r.Kategori == "Sertifika" || r.Kategori == "Egitim");
                        break;
                    case "Ozel":
                        sorgu = sorgu.Where(r => r.Kategori == "Ozel" || r.IlgiAlaniId != null);
                        break;
                    case "Kaydedilenler":
                        sorgu = sorgu.Where(r => r.KaydedildiMi);
                        break;
                }
            }

            if (minPuan.HasValue && minPuan.Value is >= 1 and <= 10)
            {
                sorgu = sorgu.Where(r => r.OnemPuani >= minPuan.Value);
            }

            if (sadeceOkunmamis)
            {
                sorgu = sorgu.Where(r => !r.OkunduMu);
            }

            if (!string.IsNullOrWhiteSpace(ara))
            {
                var q = ara.Trim();
                sorgu = sorgu.Where(r =>
                    r.Baslik.Contains(q) ||
                    (r.Ozet != null && r.Ozet.Contains(q)) ||
                    (r.Kaynak != null && r.Kaynak.Contains(q)) ||
                    (r.NedenOnemli != null && r.NedenOnemli.Contains(q)));
            }

            sorgu = string.Equals(sirala, "tarih", StringComparison.OrdinalIgnoreCase)
                ? sorgu.OrderByDescending(r => r.YayinTarihi).ThenByDescending(r => r.OnemPuani)
                : sorgu.OrderByDescending(r => r.OnemPuani).ThenByDescending(r => r.YayinTarihi);

            const int sayfaBoyutu = 12;
            var toplamKayit = await sorgu.CountAsync();
            var toplamSayfa = Math.Max(1, (int)Math.Ceiling(toplamKayit / (double)sayfaBoyutu));
            sayfa = Math.Clamp(sayfa, 1, toplamSayfa);

            var ogeler = await sorgu
                .Skip((sayfa - 1) * sayfaBoyutu)
                .Take(sayfaBoyutu)
                .ToListAsync();

            var vm = new RadarIndexViewModel
            {
                Ogeler = ogeler,
                IlgiAlanlari = ilgiAlanlari,
                Kategori = kategori,
                Ara = ara,
                MinPuan = minPuan,
                SadeceOkunmamis = sadeceOkunmamis,
                Sirala = string.Equals(sirala, "tarih", StringComparison.OrdinalIgnoreCase) ? "tarih" : "onem",
                Sayfa = sayfa,
                ToplamSayfa = toplamSayfa,
                ToplamKayit = toplamKayit,
                BugunEklenenSayisi = bugunEklenen,
                KritikFirsatSayisi = kritikFirsat,
                SertifikaEgitimSayisi = sertifikaEgitim,
                OkunmamisSayisi = okunmamisSayisi,
                KaydedilenSayisi = kaydedilenSayisi,
                KullaniciEmail = kullanici?.Email,
                RadarMailAktif = kullanici?.RadarMailAktif ?? true,
                RadarBultenSaati = string.IsNullOrWhiteSpace(kullanici?.RadarBultenSaati) ? "08:30" : kullanici!.RadarBultenSaati,
                RadarSabahAktif = kullanici?.RadarSabahAktif ?? true,
                RadarSabahSaat = string.IsNullOrWhiteSpace(kullanici?.RadarSabahSaat) ? "08:30" : kullanici!.RadarSabahSaat,
                RadarOgleAktif = kullanici?.RadarOgleAktif ?? true,
                RadarOgleSaat = string.IsNullOrWhiteSpace(kullanici?.RadarOgleSaat) ? "13:00" : kullanici!.RadarOgleSaat,
                RadarAksamAktif = kullanici?.RadarAksamAktif ?? true,
                RadarAksamSaat = string.IsNullOrWhiteSpace(kullanici?.RadarAksamSaat) ? "19:30" : kullanici!.RadarAksamSaat,
                RadarKritikEsik = kullanici?.RadarKritikEsik ?? 8,
                RadarKritikMailAktif = kullanici?.RadarKritikMailAktif ?? true,
                KritikMailBeklemeDakika = kullanici?.KritikMailBeklemeDakika ?? 60,
                RadarGlobalKaynakAktif = kullanici?.RadarGlobalKaynakAktif ?? true,
                SonRadarTaramaTarihi = kullanici?.SonRadarTaramaTarihi,
                SonRadarBultenTarihi = kullanici?.SonRadarBultenTarihi
            };

            return View(vm);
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
                kalanSaniye = sonuc.KalanSaniye,
                yeniSayisi = sonuc.YeniEklenenSayisi,
                aiSayisi = sonuc.AiAnalizSayisi,
                yerelSayisi = sonuc.YerelAnalizSayisi,
                kritikSayisi = sonuc.KritikMailOgeSayisi,
                fallbackNedeni = sonuc.FallbackNedeni,
                message = sonuc.Mesaj,
                taramaZamani = sonuc.TaramaZamani.ToString("dd.MM.yyyy HH:mm")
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
                return Json(new { success = false, message = "Öğe bulunamadı." });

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
                return Json(new { success = false, message = "Öğe bulunamadı." });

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

            return Json(new { success = true, adet = okunmamislar.Count, message = "Tüm Radar öğeleri okundu olarak işaretlendi." });
        }

        [HttpPost]
        public async Task<JsonResult> GoreveEkle(int id)
        {
            var kullaniciId = AktifKullaniciId;
            var oge = await _context.RadarOgeleri
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == id && r.KullaniciId == kullaniciId);

            if (oge == null)
                return Json(new { success = false, message = "Radar öğesi bulunamadı." });

            var aciklamaSb = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(oge.Ozet))
                aciklamaSb.AppendLine(oge.Ozet);
            if (!string.IsNullOrWhiteSpace(oge.NedenOnemli))
                aciklamaSb.AppendLine($"Not: {oge.NedenOnemli}");
            aciklamaSb.Append($"Kaynak ({oge.Kaynak ?? "Radar"}): {oge.Link}");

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
                    ? $"Görev oluşturuldu (Son tarih: {oge.SonTarihTahmini.Value:dd.MM.yyyy})."
                    : "Görevler listesine eklendi."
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
                return Json(new { success = false, message = "Radar öğesi bulunamadı." });

            var sb = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(oge.Ozet))
            {
                sb.AppendLine(oge.Ozet);
                sb.AppendLine();
            }
            if (!string.IsNullOrWhiteSpace(oge.NedenOnemli))
            {
                sb.AppendLine($"**Neden Önemli:** {oge.NedenOnemli}");
            }
            sb.AppendLine($"**Kaynak:** {oge.Kaynak ?? "Mizan Radar"}");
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

            return Json(new { success = true, notId = notKaydi.Id, message = "Notlarım bölümüne kaydedildi." });
        }

        [HttpPost]
        public async Task<JsonResult> YerImineAt(int id)
        {
            var kullaniciId = AktifKullaniciId;
            var oge = await _context.RadarOgeleri
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == id && r.KullaniciId == kullaniciId);

            if (oge == null)
                return Json(new { success = false, message = "Radar öğesi bulunamadı." });

            var linkKisalt = oge.Link.Length > 495 ? oge.Link[..495] : oge.Link;
            var mevcutVar = await _context.YerImleri
                .AsNoTracking()
                .AnyAsync(y => y.KullaniciId == kullaniciId && y.Durum == 1 && y.Url == linkKisalt);

            if (mevcutVar)
                return Json(new { success = true, message = "Bu bağlantı zaten Hızlı Linkler listenizde kayıtlı." });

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

            return Json(new { success = true, yerImiId = yerImi.Id, message = "Hızlı Linklere (Yer İmleri) eklendi." });
        }

        [HttpPost]
        public async Task<JsonResult> IlgiAlaniEkle([FromBody] IlgiAlaniEkleDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Ad))
                return Json(new { success = false, message = "İlgi alanı adı boş olamaz." });

            var kullaniciId = AktifKullaniciId;
            var ad = dto.Ad.Trim();
            if (ad.Length > 100) ad = ad[..100];

            var dil = string.Equals(dto.DilTercihi, "TR", StringComparison.OrdinalIgnoreCase) ? "TR" : "TR+EN";
            var ikon = string.IsNullOrWhiteSpace(dto.Ikon) ? "📡" : dto.Ikon.Trim();
            if (ikon.Length > 20) ikon = ikon[..20];

            var anahtar = string.IsNullOrWhiteSpace(dto.AnahtarKelimeler) ? null : dto.AnahtarKelimeler.Trim();
            if (anahtar != null && anahtar.Length > 400) anahtar = anahtar[..400];

            var yeni = new IlgiAlani
            {
                Ad = ad,
                AnahtarKelimeler = anahtar,
                Ikon = ikon,
                DilTercihi = dil,
                Durum = 1,
                KullaniciId = kullaniciId
            };

            _context.IlgiAlanlari.Add(yeni);
            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                message = $"\"{yeni.Ad}\" ilgi dalı eklendi.",
                ilgi = new
                {
                    id = yeni.Id,
                    ad = yeni.Ad,
                    anahtarKelimeler = yeni.AnahtarKelimeler ?? "",
                    ikon = yeni.Ikon ?? "📡",
                    dilTercihi = yeni.DilTercihi,
                    durum = yeni.Durum
                }
            });
        }

        [HttpPost]
        public async Task<JsonResult> IlgiAlaniToggle(int id)
        {
            var kullaniciId = AktifKullaniciId;
            var ilgi = await _context.IlgiAlanlari
                .FirstOrDefaultAsync(i => i.Id == id && i.KullaniciId == kullaniciId);

            if (ilgi == null)
                return Json(new { success = false, message = "İlgi alanı bulunamadı." });

            ilgi.Durum = ilgi.Durum == 1 ? 0 : 1;
            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                durum = ilgi.Durum,
                message = ilgi.Durum == 1 ? $"\"{ilgi.Ad}\" aktifleştirildi." : $"\"{ilgi.Ad}\" pasife alındı."
            });
        }

        [HttpPost]
        public async Task<JsonResult> IlgiAlaniSil(int id)
        {
            var kullaniciId = AktifKullaniciId;
            var ilgi = await _context.IlgiAlanlari
                .FirstOrDefaultAsync(i => i.Id == id && i.KullaniciId == kullaniciId);

            if (ilgi == null)
                return Json(new { success = false, message = "İlgi alanı bulunamadı." });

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

            return Json(new { success = true, message = $"\"{ilgi.Ad}\" silindi." });
        }

        [HttpPost]
        public async Task<JsonResult> AyarlariKaydet([FromBody] RadarAyarDto dto)
        {
            if (dto == null)
                return Json(new { success = false, message = "Geçersiz ayar isteği." });

            var kullaniciId = AktifKullaniciId;
            var kullanici = await _context.Kullanicilar
                .FirstOrDefaultAsync(k => k.Id == kullaniciId);

            if (kullanici == null)
                return Json(new { success = false, message = "Kullanıcı bulunamadı." });

            static string SaatDogrula(string? raw, string varsayilan)
            {
                var temiz = (raw ?? varsayilan).Trim();
                return TimeSpan.TryParseExact(temiz, @"hh\:mm", CultureInfo.InvariantCulture, out _)
                    ? temiz
                    : varsayilan;
            }

            var sabahSaat = SaatDogrula(dto.RadarSabahSaat, "08:30");
            var ogleSaat = SaatDogrula(dto.RadarOgleSaat, "13:00");
            var aksamSaat = SaatDogrula(dto.RadarAksamSaat, "19:30");

            kullanici.RadarMailAktif = dto.RadarMailAktif;
            kullanici.RadarSabahAktif = dto.RadarSabahAktif;
            kullanici.RadarSabahSaat = sabahSaat;
            kullanici.RadarOgleAktif = dto.RadarOgleAktif;
            kullanici.RadarOgleSaat = ogleSaat;
            kullanici.RadarAksamAktif = dto.RadarAksamAktif;
            kullanici.RadarAksamSaat = aksamSaat;
            kullanici.RadarBultenSaati = sabahSaat;
            kullanici.RadarKritikEsik = Math.Clamp(dto.RadarKritikEsik, 1, 10);
            kullanici.RadarKritikMailAktif = dto.RadarKritikMailAktif;
            kullanici.KritikMailBeklemeDakika = Math.Clamp(dto.KritikMailBeklemeDakika, 5, 1440);
            kullanici.RadarGlobalKaynakAktif = dto.RadarGlobalKaynakAktif;

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Radar bülten, slot ve bekleme ayarları kaydedildi." });
        }

        public sealed class IlgiAlaniEkleDto
        {
            public string Ad { get; set; } = string.Empty;
            public string? AnahtarKelimeler { get; set; }
            public string? Ikon { get; set; }
            public string? DilTercihi { get; set; }
        }

        public sealed class RadarAyarDto
        {
            public bool RadarMailAktif { get; set; } = true;
            public string? RadarBultenSaati { get; set; } = "08:30";
            public bool RadarSabahAktif { get; set; } = true;
            public string RadarSabahSaat { get; set; } = "08:30";
            public bool RadarOgleAktif { get; set; } = true;
            public string RadarOgleSaat { get; set; } = "13:00";
            public bool RadarAksamAktif { get; set; } = true;
            public string RadarAksamSaat { get; set; } = "19:30";
            public int RadarKritikEsik { get; set; } = 8;
            public bool RadarKritikMailAktif { get; set; } = true;
            public int KritikMailBeklemeDakika { get; set; } = 60;
            public bool RadarGlobalKaynakAktif { get; set; } = true;
        }
    }
}
