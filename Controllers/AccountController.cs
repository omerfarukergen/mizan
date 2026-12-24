using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models;
using Mizan.Models.ViewModels;
using Mizan.Services;

namespace Mizan.Controllers
{
    public class AccountController : Controller
    {
        private readonly MizanDbContext _context;
        private readonly IEmailService _emailService;
        private readonly IWebHostEnvironment _env;
        private readonly IPasswordHasher<Kullanici> _passwordHasher;
        private readonly GirisDenemeSinirlayici _denemeSinirlayici;
        private readonly ILogger<AccountController> _logger;

        private const long MaxProfilResimBoyutu = 3 * 1024 * 1024; // 3 MB

        public AccountController(
            MizanDbContext context,
            IEmailService emailService,
            IWebHostEnvironment env,
            IPasswordHasher<Kullanici> passwordHasher,
            GirisDenemeSinirlayici denemeSinirlayici,
            ILogger<AccountController> logger)
        {
            _context = context;
            _emailService = emailService;
            _env = env;
            _passwordHasher = passwordHasher;
            _denemeSinirlayici = denemeSinirlayici;
            _logger = logger;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Ajanda");
            }

            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var kullaniciAdi = model.KullaniciAdi.Trim();
            var adres = HttpContext.Connection.RemoteIpAddress?.ToString();
            if (!_denemeSinirlayici.DenemeyeIzinVar(adres, kullaniciAdi))
            {
                _logger.LogWarning("Çok fazla giriş denemesi engellendi. Adres: {Adres}", adres);
                ModelState.AddModelError(string.Empty,
                    $"Çok fazla giriş denemesi yapıldı. Lütfen {GirisDenemeSinirlayici.Pencere.TotalMinutes:0} dakika sonra tekrar deneyin.");
                return View(model);
            }

            var kullanici = await _context.Kullanicilar
                .FirstOrDefaultAsync(k => k.KullaniciAdi == kullaniciAdi);

            if (kullanici == null || kullanici.Durum != 1)
            {
                ModelState.AddModelError(string.Empty, "Kullanıcı adı veya parola hatalı.");
                return View(model);
            }

            var parolaGecerli = await ParolaDogrulaVeGerekirseYukseltAsync(kullanici, model.Parola);
            if (!parolaGecerli)
            {
                ModelState.AddModelError(string.Empty, "Kullanıcı adı veya parola hatalı.");
                return View(model);
            }

            _denemeSinirlayici.HesabiSifirla(adres, kullaniciAdi);

            var varsayilanParola = model.Parola == ParolaDegistirmeFiltresi.VarsayilanParola;
            if (varsayilanParola && !_env.IsDevelopment())
            {
                // Herkesin bildiği parola yayındaki sitede geçerli olmamalı
                _logger.LogWarning(
                    "Varsayılan parolayla giriş engellendi (Kullanıcı #{KullaniciId}). Parolayı geliştirme ortamında değiştirin.",
                    kullanici.Id);
                ModelState.AddModelError(string.Empty,
                    "Bu hesap hâlâ varsayılan parolayı kullanıyor ve yayındaki sitede kapalı. Parolayı önce geliştirme ortamında değiştirin.");
                return View(model);
            }

            await SignInKullaniciAsync(kullanici, model.BeniHatirla, varsayilanParola);

            if (varsayilanParola)
            {
                TempData["Hata"] = ParolaDegistirmeFiltresi.Mesaj;
                return RedirectToAction(nameof(Profil));
            }

            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return Redirect(model.ReturnUrl);
            }

            return RedirectToAction("Index", "Ajanda");
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Ajanda");
            }

            return View(new RegisterViewModel());
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var kullaniciAdi = model.KullaniciAdi.Trim();
            var mevcut = await _context.Kullanicilar.AnyAsync(k => k.KullaniciAdi == kullaniciAdi);
            if (mevcut)
            {
                ModelState.AddModelError(nameof(model.KullaniciAdi), "Bu kullanıcı adı zaten kullanılıyor.");
                return View(model);
            }

            var yeniKullanici = new Kullanici
            {
                AdSoyad = model.AdSoyad.Trim(),
                KullaniciAdi = kullaniciAdi,
                ParaBirimi = "₺",
                KayitTarihi = DateTime.Now,
                EmailHatirlatmaAktif = true,
                TarayiciBildirimAktif = true,
                Rol = "User",
                Durum = 1
            };
            yeniKullanici.Parola = _passwordHasher.HashPassword(yeniKullanici, model.Parola);

            _context.Kullanicilar.Add(yeniKullanici);
            await _context.SaveChangesAsync();

            await SignInKullaniciAsync(yeniKullanici, true, parolaDegistirmeli: false);
            return RedirectToAction("Index", "Ajanda");
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("CookieAuth");
            return RedirectToAction("Login", "Account");
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profil()
        {
            var kullaniciId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var kullanici = await _context.Kullanicilar.AsNoTracking().FirstOrDefaultAsync(k => k.Id == kullaniciId);
            if (kullanici == null) return NotFound();

            var model = await ProfilViewModelOlusturAsync(kullanici);
            return View(model);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profil(ProfilViewModel model, IFormFile? profilResmi)
        {
            var kullaniciId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var kullanici = await _context.Kullanicilar.FirstOrDefaultAsync(k => k.Id == kullaniciId);
            if (kullanici == null) return NotFound();

            string? yeniResim = null;
            if (profilResmi != null && profilResmi.Length > 0)
            {
                var (basarili, yolVeyaHata) = await ProfilResmiKaydetAsync(profilResmi);
                if (!basarili) ModelState.AddModelError("profilResmi", yolVeyaHata);
                else yeniResim = yolVeyaHata;
            }

            if (!ModelState.IsValid)
            {
                FizikselDosyaSil(yeniResim);
                var doluModel = await ProfilViewModelOlusturAsync(kullanici);
                doluModel.AdSoyad = model.AdSoyad;
                doluModel.Email = model.Email;
                doluModel.Unvan = model.Unvan;
                doluModel.Telefon = model.Telefon;
                doluModel.ParaBirimi = model.ParaBirimi;
                doluModel.AylikTasarrufHedefi = model.AylikTasarrufHedefi;
                doluModel.EmailHatirlatmaAktif = model.EmailHatirlatmaAktif;
                doluModel.TarayiciBildirimAktif = model.TarayiciBildirimAktif;
                return View(doluModel);
            }

            kullanici.AdSoyad = model.AdSoyad.Trim();
            kullanici.Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim();
            kullanici.Unvan = string.IsNullOrWhiteSpace(model.Unvan) ? null : model.Unvan.Trim();
            kullanici.Telefon = string.IsNullOrWhiteSpace(model.Telefon) ? null : model.Telefon.Trim();
            kullanici.ParaBirimi = model.ParaBirimi is "₺" or "$" or "€" ? model.ParaBirimi : "₺";
            kullanici.AylikTasarrufHedefi = model.AylikTasarrufHedefi.HasValue && model.AylikTasarrufHedefi.Value > 0
                ? model.AylikTasarrufHedefi.Value
                : null;
            kullanici.EmailHatirlatmaAktif = model.EmailHatirlatmaAktif;
            kullanici.TarayiciBildirimAktif = model.TarayiciBildirimAktif;

            // Eski fotoğraf ancak yenisi kaydedildikten sonra silinir
            var eskiResim = yeniResim == null ? null : kullanici.ProfilResmiYolu;
            kullanici.ProfilResmiYolu = yeniResim ?? kullanici.ProfilResmiYolu;

            await _context.SaveChangesAsync();
            FizikselDosyaSil(eskiResim);
            await SignInKullaniciAsync(kullanici, true);

            TempData["Mesaj"] = "Profil ve tercihleriniz kaydedildi.";
            return RedirectToAction(nameof(Profil));
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProfilResmiKaldir()
        {
            var kullaniciId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var kullanici = await _context.Kullanicilar.FirstOrDefaultAsync(k => k.Id == kullaniciId);
            if (kullanici != null && !string.IsNullOrWhiteSpace(kullanici.ProfilResmiYolu))
            {
                FizikselDosyaSil(kullanici.ProfilResmiYolu);
                kullanici.ProfilResmiYolu = null;
                await _context.SaveChangesAsync();
                await SignInKullaniciAsync(kullanici, true);
                TempData["Mesaj"] = "Profil fotoğrafı kaldırıldı.";
            }

            return RedirectToAction(nameof(Profil));
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SifreDegistir(SifreDegistirViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Hata"] = "Lütfen parola alanlarını eksiksiz ve uyumlu doldurun (en az 8 karakter).";
                return RedirectToAction(nameof(Profil));
            }

            var kullaniciId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var kullanici = await _context.Kullanicilar.FirstOrDefaultAsync(k => k.Id == kullaniciId);
            if (kullanici == null) return NotFound();

            var mevcutGecerli = await ParolaDogrulaVeGerekirseYukseltAsync(kullanici, model.MevcutParola);
            if (!mevcutGecerli)
            {
                TempData["Hata"] = "Mevcut parolanız hatalı.";
                return RedirectToAction(nameof(Profil));
            }

            kullanici.Parola = _passwordHasher.HashPassword(kullanici, model.YeniParola);
            await _context.SaveChangesAsync();
            await SignInKullaniciAsync(kullanici, true, parolaDegistirmeli: false);

            TempData["Mesaj"] = "Parolan güncellendi. Diğer cihazlardaki oturumların kapatıldı.";
            return RedirectToAction(nameof(Profil));
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TestMailGonder()
        {
            var kullaniciId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var kullanici = await _context.Kullanicilar.AsNoTracking().FirstOrDefaultAsync(k => k.Id == kullaniciId);
            if (kullanici == null || string.IsNullOrWhiteSpace(kullanici.Email))
            {
                TempData["Hata"] = "Önce geçerli bir e-posta adresi kaydedin.";
                return RedirectToAction(nameof(Profil));
            }

            if (!_emailService.AyarliMi)
            {
                TempData["Hata"] = "E-posta gönderilmedi: uygulamada e-posta ayarı yapılmamış.";
                return RedirectToAction(nameof(Profil));
            }

            if (!_denemeSinirlayici.TestEpostasinaIzinVar(kullaniciId))
            {
                TempData["Hata"] = $"Çok fazla test e-postası istedin. {GirisDenemeSinirlayici.Pencere.TotalMinutes:0} dakika sonra yeniden dene.";
                return RedirectToAction(nameof(Profil));
            }

            var ad = HtmlEncoder.Default.Encode(kullanici.AdSoyad ?? kullanici.KullaniciAdi);
            var html = $@"
<div style=""background:#121214;color:#f4f4f5;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',sans-serif;padding:28px;border-radius:12px;max-width:480px;margin:0 auto;border:1px solid #27272a;"">
  <div style=""font-size:12px;color:#a1a1aa;letter-spacing:0.06em;text-transform:uppercase;margin-bottom:8px;"">Mizan</div>
  <h2 style=""margin:0 0 10px;font-size:19px;color:#f4f4f5;"">Hatırlatma E-Postası Hazır ✓</h2>
  <p style=""margin:0;font-size:14px;color:#a1a1aa;line-height:1.6;"">Merhaba {ad}, Mizan e-posta bildirimlerin başarıyla bağlandı. Görevlerine hatırlatma zamanı eklediğinde buraya otomatik bildirim gelecek.</p>
</div>";

            var basarili = await _emailService.SendEmailAsync(kullanici.Email, "Mizan — Test Hatırlatma E-Postası", html);
            TempData[basarili ? "Mesaj" : "Hata"] = basarili
                ? $"Test e-postası {kullanici.Email} adresine gönderildi."
                : "E-posta gönderilemedi. E-posta ayarlarını kontrol et.";

            return RedirectToAction(nameof(Profil));
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> TamYedekIndir(CancellationToken cancellationToken)
        {
            var kullaniciId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var kullanici = await _context.Kullanicilar
                .AsNoTracking()
                .FirstOrDefaultAsync(k => k.Id == kullaniciId, cancellationToken);

            if (kullanici == null) return NotFound();

            var kisiselKategoriler = await _context.Kategoriler
                .AsNoTracking()
                .Where(k => k.KullaniciId == kullaniciId)
                .OrderBy(k => k.Id)
                .Select(k => new
                {
                    k.Id,
                    k.KategoriAdi,
                    k.Tur,
                    k.Ikon,
                    k.Renk,
                    k.AylikButceLimiti,
                    k.Durum
                })
                .ToListAsync(cancellationToken);

            var notlar = await _context.Notlar
                .AsNoTracking()
                .Include(n => n.Kategori)
                .Include(n => n.Gorseller)
                .Where(n => n.KullaniciId == kullaniciId)
                .OrderByDescending(n => n.GuncellemeTarihi)
                .Select(n => new
                {
                    n.Id,
                    n.Baslik,
                    n.Icerik,
                    Kategori = n.Kategori != null ? n.Kategori.KategoriAdi : null,
                    n.SabitlendiMi,
                    n.KapakResmiYolu,
                    n.OlusturmaTarihi,
                    n.GuncellemeTarihi,
                    n.Durum,
                    Gorseller = n.Gorseller.Select(g => new { g.DosyaYolu, g.YuklenmeTarihi }).ToList()
                })
                .ToListAsync(cancellationToken);

            var gorevler = await _context.Gorevler
                .AsNoTracking()
                .Include(g => g.Kategori)
                .Include(g => g.AltGorevler)
                .Where(g => g.KullaniciId == kullaniciId)
                .OrderByDescending(g => g.Id)
                .Select(g => new
                {
                    g.Id,
                    g.Baslik,
                    g.Aciklama,
                    g.SonTarih,
                    g.HatirlatmaZamani,
                    g.Oncelik,
                    g.TamamlandiMi,
                    g.Durum,
                    Kategori = g.Kategori != null ? g.Kategori.KategoriAdi : null,
                    g.NotKaydiId,
                    AltGorevler = g.AltGorevler.OrderBy(a => a.Sira).Select(a => new
                    {
                        a.Baslik,
                        a.TamamlandiMi,
                        a.Sira
                    }).ToList()
                })
                .ToListAsync(cancellationToken);

            var gelirGiderler = await _context.Harcamalar
                .AsNoTracking()
                .Include(h => h.Kategori)
                .Where(h => h.KullaniciId == kullaniciId)
                .OrderByDescending(h => h.Tarih)
                .Select(h => new
                {
                    h.Id,
                    h.Baslik,
                    h.Tutar,
                    h.IslemTuru,
                    h.Ikon,
                    h.Tarih,
                    h.HesaplamaNotu,
                    h.FisResmiYolu,
                    h.TekrarEdenIslemId,
                    h.Durum,
                    Kategori = h.Kategori != null ? h.Kategori.KategoriAdi : null
                })
                .ToListAsync(cancellationToken);

            var tekrarEdenIslemler = await _context.TekrarEdenIslemler
                .AsNoTracking()
                .Include(t => t.Kategori)
                .Where(t => t.KullaniciId == kullaniciId)
                .OrderBy(t => t.Id)
                .Select(t => new
                {
                    t.Id,
                    t.Baslik,
                    t.Tutar,
                    t.IslemTuru,
                    t.Periyot,
                    t.IslemGunu,
                    t.SonIslenmeTarihi,
                    t.AktifMi,
                    t.Durum,
                    Kategori = t.Kategori != null ? t.Kategori.KategoriAdi : null
                })
                .ToListAsync(cancellationToken);

            var aliskanliklar = await _context.Aliskanliklar
                .AsNoTracking()
                .Include(a => a.Kayitlar)
                .Where(a => a.KullaniciId == kullaniciId)
                .OrderBy(a => a.Id)
                .Select(a => new
                {
                    a.Id,
                    a.Ad,
                    a.Ikon,
                    a.HedefGunSayisi,
                    a.Durum,
                    Kayitlar = a.Kayitlar.OrderByDescending(k => k.Tarih).Select(k => new
                    {
                        Tarih = k.Tarih.ToString("yyyy-MM-dd"),
                        k.TamamlandiMi
                    }).ToList()
                })
                .ToListAsync(cancellationToken);

            var odakOturumlari = await _context.OdakOturumlari
                .AsNoTracking()
                .Where(o => o.KullaniciId == kullaniciId)
                .OrderByDescending(o => o.BaslangicZamani)
                .Select(o => new
                {
                    o.Id,
                    o.Mod,
                    o.SureDakika,
                    o.BaslangicZamani,
                    o.BitisZamani,
                    o.GorevId
                })
                .ToListAsync(cancellationToken);

            var yerImleri = await _context.YerImleri
                .AsNoTracking()
                .Where(y => y.KullaniciId == kullaniciId)
                .OrderBy(y => y.Sira)
                .Select(y => new { y.Id, y.Baslik, y.Url, y.Ikon, y.Sira, y.Durum })
                .ToListAsync(cancellationToken);

            var gelenKutusu = await _context.GelenKutusu
                .AsNoTracking()
                .Where(g => g.KullaniciId == kullaniciId)
                .OrderByDescending(g => g.OlusturmaTarihi)
                .Select(g => new { g.Id, g.Icerik, g.OlusturmaTarihi, g.IslendiMi, g.Durum })
                .ToListAsync(cancellationToken);

            var gunSonuOzetleri = await _context.GunSonuOzetleri
                .AsNoTracking()
                .Where(g => g.KullaniciId == kullaniciId)
                .OrderByDescending(g => g.Tarih)
                .Select(g => new { g.Id, Tarih = g.Tarih.ToString("yyyy-MM-dd"), g.Mod, g.GunSonuNotu, g.ErtelenenGorevSayisi })
                .ToListAsync(cancellationToken);

            var onemliGunler = await _context.OnemliGunler
                .AsNoTracking()
                .Where(o => o.KullaniciId == kullaniciId)
                .OrderBy(o => o.HedefTarih)
                .Select(o => new { o.Id, o.Baslik, HedefTarih = o.HedefTarih.ToString("yyyy-MM-dd"), o.Aciklama, o.SabitlendiMi, o.Durum })
                .ToListAsync(cancellationToken);

            var finansHedefleri = await _context.FinansHedefleri
                .AsNoTracking()
                .Where(f => f.KullaniciId == kullaniciId)
                .OrderBy(f => f.Id)
                .Select(f => new { f.Id, f.Baslik, f.HedefTutar, f.BirikenTutar, f.HedefTarih, f.Durum })
                .ToListAsync(cancellationToken);

            var butceLimitleri = await _context.KullaniciButceLimitleri
                .AsNoTracking()
                .Where(b => b.KullaniciId == kullaniciId)
                .OrderBy(b => b.KategoriId)
                .Select(b => new { Kategori = b.Kategori != null ? b.Kategori.KategoriAdi : null, b.AylikLimit })
                .ToListAsync(cancellationToken);

            var radarIlgiAlanlari = await _context.IlgiAlanlari
                .AsNoTracking()
                .Where(i => i.KullaniciId == kullaniciId)
                .OrderBy(i => i.Id)
                .Select(i => new { i.Id, i.Ad, i.AnahtarKelimeler, i.Ikon, i.DilTercihi, i.Durum })
                .ToListAsync(cancellationToken);

            var kaydedilenRadarOgeleri = await _context.RadarOgeleri
                .AsNoTracking()
                .Where(r => r.KullaniciId == kullaniciId && r.KaydedildiMi)
                .OrderByDescending(r => r.YayinTarihi)
                .Select(r => new
                {
                    r.Id,
                    r.Baslik,
                    r.Ozet,
                    r.NedenOnemli,
                    r.Link,
                    r.Kaynak,
                    r.Kategori,
                    r.OnemPuani,
                    r.YayinTarihi,
                    r.SonTarihTahmini,
                    r.AnalizKaynagi
                })
                .ToListAsync(cancellationToken);

            // Parola hash'i veya güvenlik token'ları KESİNLİKLE dahil edilmez
            var yedek = new
            {
                SemaVersiyonu = "1.0",
                Uygulama = "Mizan",
                OlusturmaTarihi = DateTime.Now,
                Profil = new
                {
                    kullanici.KullaniciAdi,
                    kullanici.AdSoyad,
                    kullanici.Email,
                    kullanici.Unvan,
                    kullanici.Telefon,
                    kullanici.ParaBirimi,
                    kullanici.AylikTasarrufHedefi,
                    kullanici.KayitTarihi,
                    kullanici.EmailHatirlatmaAktif,
                    kullanici.TarayiciBildirimAktif,
                    kullanici.RadarMailAktif,
                    kullanici.RadarSabahAktif,
                    kullanici.RadarSabahSaat,
                    kullanici.RadarOgleAktif,
                    kullanici.RadarOgleSaat,
                    kullanici.RadarAksamAktif,
                    kullanici.RadarAksamSaat,
                    kullanici.RadarKritikEsik,
                    kullanici.RadarKritikMailAktif,
                    kullanici.KritikMailBeklemeDakika,
                    kullanici.RadarGlobalKaynakAktif
                },
                KisiselKategoriler = kisiselKategoriler,
                Notlar = notlar,
                Gorevler = gorevler,
                GelirGiderler = gelirGiderler,
                TekrarEdenIslemler = tekrarEdenIslemler,
                Aliskanliklar = aliskanliklar,
                OdakOturumlari = odakOturumlari,
                YerImleri = yerImleri,
                GelenKutusu = gelenKutusu,
                GunSonuOzetleri = gunSonuOzetleri,
                OnemliGunler = onemliGunler,
                FinansHedefleri = finansHedefleri,
                ButceLimitleri = butceLimitleri,
                RadarIlgiAlanlari = radarIlgiAlanlari,
                KaydedilenRadarOgeleri = kaydedilenRadarOgeleri
            };

            var json = JsonSerializer.Serialize(yedek, new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });

            var bytes = Encoding.UTF8.GetBytes(json);
            var dosyaAdi = $"mizan-yedek-{DateTime.Today:yyyy-MM-dd}.json";
            return File(bytes, "application/json; charset=utf-8", dosyaAdi);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Kullanicilar()
        {
            var kullanicilar = await _context.Kullanicilar
                .AsNoTracking()
                .OrderBy(k => k.Id)
                .ToListAsync();

            return View(kullanicilar);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<JsonResult> DurumGuncelle(int id)
        {
            var mevcutId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (id == mevcutId)
            {
                return Json(new { success = false, message = "Kendi hesabınızı pasif yapamazsınız." });
            }

            var kullanici = await _context.Kullanicilar.FindAsync(id);
            if (kullanici == null)
            {
                return Json(new { success = false, message = "Kullanıcı bulunamadı." });
            }

            kullanici.Durum = kullanici.Durum == 1 ? 0 : 1;
            await _context.SaveChangesAsync();

            return Json(new { success = true, durum = kullanici.Durum });
        }

        private async Task<ProfilViewModel> ProfilViewModelOlusturAsync(Kullanici kullanici)
        {
            var toplamTamamlananGorev = await _context.Gorevler
                .AsNoTracking()
                .CountAsync(g => g.KullaniciId == kullanici.Id && g.Durum == 1 && g.TamamlandiMi);

            var toplamNot = await _context.Notlar
                .AsNoTracking()
                .CountAsync(n => n.KullaniciId == kullanici.Id && n.Durum == 1);

            var aliskanliklar = await _context.Aliskanliklar
                .AsNoTracking()
                .Include(a => a.Kayitlar)
                .Where(a => a.KullaniciId == kullanici.Id && a.Durum == 1)
                .ToListAsync();

            int enUzunSeri = 0;
            foreach (var a in aliskanliklar)
            {
                var gunler = a.Kayitlar.Where(k => k.TamamlandiMi).Select(k => k.Tarih.Date).OrderBy(d => d).ToList();
                int aktif = 0;
                DateTime? onceki = null;
                foreach (var g in gunler)
                {
                    if (onceki.HasValue && (g - onceki.Value).Days == 1) aktif++;
                    else aktif = 1;
                    if (aktif > enUzunSeri) enUzunSeri = aktif;
                    onceki = g;
                }
            }

            return new ProfilViewModel
            {
                AdSoyad = kullanici.AdSoyad ?? string.Empty,
                KullaniciAdi = kullanici.KullaniciAdi,
                Email = kullanici.Email,
                Unvan = kullanici.Unvan,
                Telefon = kullanici.Telefon,
                ParaBirimi = string.IsNullOrWhiteSpace(kullanici.ParaBirimi) ? "₺" : kullanici.ParaBirimi,
                AylikTasarrufHedefi = kullanici.AylikTasarrufHedefi,
                EmailHatirlatmaAktif = kullanici.EmailHatirlatmaAktif,
                TarayiciBildirimAktif = kullanici.TarayiciBildirimAktif,
                ProfilResmiYolu = kullanici.ProfilResmiYolu,
                Rol = kullanici.Rol,
                KayitTarihi = kullanici.KayitTarihi == default ? DateTime.Today : kullanici.KayitTarihi,
                ToplamTamamlananGorev = toplamTamamlananGorev,
                ToplamNotSayisi = toplamNot,
                EnUzunAliskanlikSerisi = enUzunSeri
            };
        }

        private async Task<bool> ParolaDogrulaVeGerekirseYukseltAsync(Kullanici kullanici, string girilenParola)
        {
            if (string.IsNullOrEmpty(kullanici.Parola) || string.IsNullOrEmpty(girilenParola))
                return false;

            // Kayıtlı değer zaten hash ise yalnızca hash doğrulaması geçerlidir;
            // aksi halde veritabanındaki hash metni parola yerine kullanılabilirdi.
            if (ParolaHashMi(kullanici.Parola))
            {
                var sonuc = _passwordHasher.VerifyHashedPassword(kullanici, kullanici.Parola, girilenParola);
                if (sonuc == PasswordVerificationResult.Success)
                {
                    return true;
                }

                if (sonuc == PasswordVerificationResult.SuccessRehashNeeded)
                {
                    kullanici.Parola = _passwordHasher.HashPassword(kullanici, girilenParola);
                    await _context.SaveChangesAsync();
                    return true;
                }

                return false;
            }

            // Eski düz metin kayıtlar (ör. demo seed "1234") eşleşirse anında PBKDF2 hash'e yükselt
            if (string.Equals(kullanici.Parola, girilenParola, StringComparison.Ordinal))
            {
                kullanici.Parola = _passwordHasher.HashPassword(kullanici, girilenParola);
                await _context.SaveChangesAsync();
                return true;
            }

            return false;
        }

        /// <summary>
        /// ASP.NET Identity hash'i mi? (Base64; ilk bayt biçim işareti 0x00 = v2, 0x01 = v3; v2 tam 49 bayttır, v3 daha uzundur.)
        /// </summary>
        private static bool ParolaHashMi(string deger)
        {
            Span<byte> baytlar = stackalloc byte[256];
            return Convert.TryFromBase64String(deger, baytlar, out var uzunluk)
                && uzunluk >= 49
                && baytlar[0] is 0x00 or 0x01;
        }

        private Task<(bool Basarili, string YolVeyaHata)> ProfilResmiKaydetAsync(IFormFile dosya)
        {
            return DosyaDogrulamaHelper.GuvenliGorselKaydetAsync(
                dosya,
                _env.WebRootPath,
                "ProfileImages",
                MaxProfilResimBoyutu,
                gifIzinli: false);
        }

        private void FizikselDosyaSil(string? goreceliYol)
        {
            DosyaDogrulamaHelper.GuvenliGorselSil(_env.WebRootPath, goreceliYol);
        }

        /// <param name="parolaDegistirmeli">null ise mevcut oturumdaki zorunluluk aynen korunur.</param>
        private async Task SignInKullaniciAsync(Kullanici kullanici, bool isPersistent, bool? parolaDegistirmeli = null)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, kullanici.Id.ToString()),
                new(ClaimTypes.Name, kullanici.KullaniciAdi),
                new("AdSoyad", string.IsNullOrWhiteSpace(kullanici.AdSoyad) ? kullanici.KullaniciAdi : kullanici.AdSoyad),
                new("ProfilResmi", kullanici.ProfilResmiYolu ?? string.Empty),
                new("ParaBirimi", string.IsNullOrWhiteSpace(kullanici.ParaBirimi) ? "₺" : kullanici.ParaBirimi),
                new("TarayiciBildirim", kullanici.TarayiciBildirimAktif ? "1" : "0"),
                new(ClaimTypes.Role, kullanici.Rol),
                new(OturumDamgasi.ClaimTuru, OturumDamgasi.Hesapla(kullanici.Parola))
            };

            if (parolaDegistirmeli ?? User.HasClaim(ParolaDegistirmeFiltresi.ClaimTuru, "1"))
            {
                claims.Add(new Claim(ParolaDegistirmeFiltresi.ClaimTuru, "1"));
            }

            var identity = new ClaimsIdentity(claims, "CookieAuth");
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync("CookieAuth", principal, new AuthenticationProperties
            {
                IsPersistent = isPersistent,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
            });
        }
    }
}
