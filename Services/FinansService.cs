using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Mizan.Controllers;
using Mizan.Data;
using Mizan.Models;
using Mizan.Models.ViewModels;

namespace Mizan.Services
{
    public class FinansService : IFinansService
    {
        private readonly MizanDbContext _context;
        private readonly ITekrarEdenIslemService _tekrarService;

        public FinansService(MizanDbContext context, ITekrarEdenIslemService tekrarService)
        {
            _context = context;
            _tekrarService = tekrarService;
        }

        public async Task<FinansIndexViewModel> FinansPaneliGetirAsync(
            int kullaniciId,
            string? tab,
            string? islemTuru,
            string? arama,
            int? kategoriId,
            DateTime? baslangic,
            DateTime? bitis,
            int sayfa,
            CancellationToken cancellationToken = default)
        {
            const int pageSize = 8;
            if (sayfa < 1) sayfa = 1;

            var aktifSekme = tab is "tekrar" or "butce" ? tab : "islemler";
            await _tekrarService.GünüGelenleriIsleAsync(kullaniciId, cancellationToken);

            var kullanici = await _context.Kullanicilar
                .AsNoTracking()
                .FirstOrDefaultAsync(k => k.Id == kullaniciId, cancellationToken);
            var paraBirimi = string.IsNullOrWhiteSpace(kullanici?.ParaBirimi) ? "₺" : kullanici!.ParaBirimi;

            var simdi = DateTime.Now;
            var bugun = DateTime.Today;
            var ayBasi = new DateTime(simdi.Year, simdi.Month, 1);
            var sonrakiAyBasi = ayBasi.AddMonths(1);
            var tr = new CultureInfo("tr-TR");

            // Bu ay gelir / gider özeti
            var buAyKayitlar = await _context.Harcamalar
                .AsNoTracking()
                .Include(h => h.Kategori)
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1 && h.Tarih >= ayBasi && h.Tarih < sonrakiAyBasi)
                .ToListAsync(cancellationToken);

            var gecenAyBasi = ayBasi.AddMonths(-1);
            var gecenAyGiderler = await _context.Harcamalar
                .AsNoTracking()
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1 && h.IslemTuru != "Gelir" && h.Tarih >= gecenAyBasi && h.Tarih < ayBasi)
                .Select(h => new { h.KategoriId, h.Tutar })
                .ToListAsync(cancellationToken);

            var buAyGelir = buAyKayitlar.Where(x => x.IslemTuru == "Gelir").Sum(x => x.Tutar);
            var buAyGider = buAyKayitlar.Where(x => x.IslemTuru != "Gelir").Sum(x => x.Tutar);

            // Bu ayın en büyük 3 harcaması
            var enBuyuk3 = buAyKayitlar
                .Where(x => x.IslemTuru != "Gelir")
                .OrderByDescending(x => x.Tutar)
                .Take(3)
                .ToList();

            // Son 6 Ay Gelir vs Gider Çubuk Grafiği
            var altiAyBasi = ayBasi.AddMonths(-5);
            var altiAyKayitlar = await _context.Harcamalar
                .AsNoTracking()
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1 && h.Tarih >= altiAyBasi && h.Tarih < sonrakiAyBasi)
                .Select(h => new { h.Tarih.Year, h.Tarih.Month, h.IslemTuru, h.Tutar })
                .ToListAsync(cancellationToken);

            var son6AyVerisi = new List<AylikNakitAkisDto>();
            for (int i = 5; i >= 0; i--)
            {
                var ay = ayBasi.AddMonths(-i);
                var ayVerileri = altiAyKayitlar.Where(x => x.Year == ay.Year && x.Month == ay.Month).ToList();
                var ayAdi = ay.ToString("MMM", tr);
                son6AyVerisi.Add(new AylikNakitAkisDto
                {
                    AyEtiketi = char.ToUpper(ayAdi[0], tr) + ayAdi[1..],
                    Gelir = ayVerileri.Where(x => x.IslemTuru == "Gelir").Sum(x => x.Tutar),
                    Gider = ayVerileri.Where(x => x.IslemTuru != "Gelir").Sum(x => x.Tutar)
                });
            }

            // Kategori Dağılım Tablosu & Donut Chart (Bu Ay vs Geçen Ay)
            var gecenAyKatMap = gecenAyGiderler
                .GroupBy(x => x.KategoriId ?? 0)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Tutar));

            var kategoriDagilimTablosu = buAyKayitlar
                .Where(x => x.IslemTuru != "Gelir")
                .GroupBy(x => new
                {
                    KatId = x.KategoriId ?? 0,
                    Ad = x.Kategori?.KategoriAdi ?? "Diğer",
                    Ikon = x.Kategori?.Ikon ?? "🏷️",
                    Renk = x.Kategori?.Renk ?? "#94a3b8"
                })
                .Select(g =>
                {
                    var buAyTutar = g.Sum(x => x.Tutar);
                    var gecenAyTutar = gecenAyKatMap.GetValueOrDefault(g.Key.KatId);
                    int? degisim = gecenAyTutar > 0
                        ? (int)Math.Round((buAyTutar - gecenAyTutar) * 100m / gecenAyTutar)
                        : null;
                    return new KategoriDagilimSatirDto
                    {
                        KategoriAdi = g.Key.Ad,
                        Ikon = g.Key.Ikon,
                        Renk = g.Key.Renk,
                        IslemAdedi = g.Count(),
                        BuAyTutar = buAyTutar,
                        GecenAyTutar = gecenAyTutar,
                        PayYuzde = buAyGider > 0 ? (int)Math.Round(buAyTutar * 100m / buAyGider) : 0,
                        DegisimYuzde = degisim
                    };
                })
                .OrderByDescending(x => x.BuAyTutar)
                .ToList();

            // En Sık Harcamalar (İlk 4)
            var gecmisGiderler = await _context.Harcamalar
                .AsNoTracking()
                .Include(h => h.Kategori)
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1 && h.IslemTuru != "Gelir")
                .OrderByDescending(h => h.Tarih)
                .ThenByDescending(h => h.Id)
                .Take(100)
                .ToListAsync(cancellationToken);

            var sikHarcamalar = gecmisGiderler
                .GroupBy(h => h.Baslik.Trim(), StringComparer.OrdinalIgnoreCase)
                .Select(g =>
                {
                    var son = g.First();
                    return new SikHarcamaDto
                    {
                        Baslik = son.Baslik,
                        KategoriId = son.KategoriId,
                        SonTutar = son.Tutar,
                        Ikon = IkonEslestirmeHelper.EslestirVeyaVarsayilan(son.Ikon, son.Baslik, son.Kategori?.Ikon),
                        Frekans = g.Count()
                    };
                })
                .OrderByDescending(x => x.Frekans)
                .ThenByDescending(x => x.SonTutar)
                .Take(4)
                .ToList();

            // Sıfır Harcama Günü Isı Haritası
            int ayGunSayisi = DateTime.DaysInMonth(bugun.Year, bugun.Month);
            var gunlukGiderMap = buAyKayitlar
                .Where(x => x.IslemTuru != "Gelir")
                .GroupBy(x => x.Tarih.Date)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Tutar));

            var harcamaYapilanGunler = gunlukGiderMap.Values.Where(v => v > 0).ToList();
            decimal gunlukOrtalama = harcamaYapilanGunler.Count > 0 ? harcamaYapilanGunler.Average() : 0m;

            var isiHaritasi = new List<HarcamaIsiGunDto>();
            int sifirGunSayisi = 0;

            for (int d = 1; d <= ayGunSayisi; d++)
            {
                var tarih = new DateTime(bugun.Year, bugun.Month, d);
                if (tarih > bugun)
                {
                    isiHaritasi.Add(new HarcamaIsiGunDto { Tarih = tarih, ToplamGider = 0m, Seviye = "future" });
                }
                else
                {
                    var tutar = gunlukGiderMap.GetValueOrDefault(tarih);
                    string seviye = tutar == 0m ? "zero" : tutar <= gunlukOrtalama ? "low" : "high";
                    if (seviye == "zero") sifirGunSayisi++;
                    isiHaritasi.Add(new HarcamaIsiGunDto { Tarih = tarih, ToplamGider = tutar, Seviye = seviye });
                }
            }

            // 1. Sekme: İşlemler listesi + filtreler
            var sorgu = FiltreliHarcamaSorgusuOlustur(kullaniciId, islemTuru, arama, kategoriId, baslangic, bitis);
            var filtrelenenToplam = await sorgu.SumAsync(h => h.IslemTuru == "Gelir" ? h.Tutar : -h.Tutar, cancellationToken);
            var toplamKayit = await sorgu.CountAsync(cancellationToken);

            var kayitlar = await sorgu
                .OrderByDescending(h => h.Tarih)
                .ThenByDescending(h => h.Id)
                .Skip((sayfa - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            // 2. Sekme: Tekrar Eden İşlemler
            var tekrarEdenlerHam = await _context.TekrarEdenIslemler
                .AsNoTracking()
                .Include(t => t.Kategori)
                .Where(t => t.KullaniciId == kullaniciId && t.Durum == 1)
                .OrderByDescending(t => t.AktifMi)
                .ThenBy(t => t.IslemGunu)
                .ToListAsync(cancellationToken);

            var tekrarEdenKartlar = tekrarEdenlerHam.Select(t =>
            {
                var sonraki = _tekrarService.SonrakiTarihiHesapla(t, bugun);
                return new TekrarEdenIslemKartDto
                {
                    Islem = t,
                    SonrakiTarih = sonraki,
                    KalanGun = Math.Max(0, (sonraki - bugun).Days)
                };
            }).OrderBy(x => !x.Islem.AktifMi).ThenBy(x => x.KalanGun).ToList();

            decimal sabitAylikGelir = tekrarEdenlerHam
                .Where(t => t.AktifMi && t.IslemTuru == "Gelir")
                .Sum(t => t.Periyot == "Haftalik" ? t.Tutar * 4m : t.Periyot == "Yillik" ? t.Tutar / 12m : t.Tutar);

            decimal sabitAylikGider = tekrarEdenlerHam
                .Where(t => t.AktifMi && t.IslemTuru != "Gelir")
                .Sum(t => t.Periyot == "Haftalik" ? t.Tutar * 4m : t.Periyot == "Yillik" ? t.Tutar / 12m : t.Tutar);

            // 3. Sekme: Bütçe Limitleri & Kumbara Hedefleri
            var tumFinansKategorileri = await FinansKategorileriniGetirAsync(kullaniciId, cancellationToken);
            var giderKategorileri = tumFinansKategorileri
                .Where(k => k.Tur == "Harcama")
                .OrderBy(k => k.KategoriAdi)
                .ToList();

            var giderMap = buAyKayitlar
                .Where(x => x.IslemTuru != "Gelir" && x.KategoriId.HasValue)
                .GroupBy(x => x.KategoriId!.Value)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Tutar));

            var kisiselLimitler = await _context.KullaniciButceLimitleri
                .AsNoTracking()
                .Where(b => b.KullaniciId == kullaniciId)
                .ToDictionaryAsync(b => b.KategoriId, b => b.AylikLimit, cancellationToken);

            var kategoriButceleri = giderKategorileri.Select(k => new KategoriButceDurumDto
            {
                KategoriId = k.Id,
                KategoriAdi = $"{(string.IsNullOrWhiteSpace(k.Ikon) ? "🏷️" : k.Ikon)} {k.KategoriAdi}",
                AylikLimit = kisiselLimitler.TryGetValue(k.Id, out var kisiselLimit) ? kisiselLimit : k.AylikButceLimiti,
                BuAyHarcanan = giderMap.GetValueOrDefault(k.Id)
            }).ToList();

            var hedefler = await _context.FinansHedefleri
                .AsNoTracking()
                .Where(f => f.KullaniciId == kullaniciId && f.Durum == 1)
                .OrderBy(f => f.HedefTarih ?? DateTime.MaxValue)
                .ToListAsync(cancellationToken);

            return new FinansIndexViewModel
            {
                AktifSekme = aktifSekme,
                ParaBirimi = paraBirimi,
                AylikTasarrufHedefi = kullanici?.AylikTasarrufHedefi,
                BuAyGelir = buAyGelir,
                BuAyGider = buAyGider,
                Islemler = new PagedListViewModel<Harcama>
                {
                    Items = kayitlar,
                    CurrentPage = sayfa,
                    PageSize = pageSize,
                    TotalCount = toplamKayit
                },
                FiltrelenenToplam = filtrelenenToplam,
                TekrarEdenler = tekrarEdenKartlar,
                SabitAylikGelir = sabitAylikGelir,
                SabitAylikGider = sabitAylikGider,
                TumFinansKategorileri = tumFinansKategorileri,
                KategoriButceleri = kategoriButceleri,
                Hedefler = hedefler,
                KategoriDagilimTablosu = kategoriDagilimTablosu,
                Son6AyVerisi = son6AyVerisi,
                EnBuyuk3Harcama = enBuyuk3,
                SikHarcamalar = sikHarcamalar,
                SifirHarcamaHaritasi = isiHaritasi,
                SifirHarcamaGunSayisi = sifirGunSayisi
            };
        }

        public async Task<(byte[] Icerik, string DosyaAdi)> CsvOlusturAsync(
            int kullaniciId,
            string? islemTuru,
            string? arama,
            int? kategoriId,
            DateTime? baslangic,
            DateTime? bitis,
            CancellationToken cancellationToken = default)
        {
            var sorgu = FiltreliHarcamaSorgusuOlustur(kullaniciId, islemTuru, arama, kategoriId, baslangic, bitis);
            var liste = await sorgu.OrderByDescending(h => h.Tarih).ToListAsync(cancellationToken);
            var tr = new CultureInfo("tr-TR");

            var sb = new StringBuilder();
            sb.AppendLine("Tarih;Tür;Başlık;Kategori;Tutar;Hesaplama Notu");

            foreach (var item in liste)
            {
                var baslik = item.Baslik.Replace(";", ",").Replace("\"", "'");
                var kat = (item.Kategori?.KategoriAdi ?? "Genel").Replace(";", ",");
                var tutar = item.Tutar.ToString("N2", tr);
                var not = (item.HesaplamaNotu ?? "").Replace(";", ",");
                sb.AppendLine($"{item.Tarih:dd.MM.yyyy};{item.IslemTuru};{baslik};{kat};{tutar};{not}");
            }

            var preamble = Encoding.UTF8.GetPreamble();
            var contentBytes = Encoding.UTF8.GetBytes(sb.ToString());
            var resultBytes = new byte[preamble.Length + contentBytes.Length];
            Buffer.BlockCopy(preamble, 0, resultBytes, 0, preamble.Length);
            Buffer.BlockCopy(contentBytes, 0, resultBytes, preamble.Length, contentBytes.Length);

            return (resultBytes, $"mizan-finans-{DateTime.Today:yyyyMMdd}.csv");
        }

        public Task<List<Kategori>> FinansKategorileriniGetirAsync(int kullaniciId, CancellationToken cancellationToken = default)
        {
            return _context.Kategoriler
                .AsNoTracking()
                .Where(k => (k.Tur == "Harcama" || k.Tur == "Gelir") && k.Durum == 1 && (k.KullaniciId == null || k.KullaniciId == kullaniciId))
                .OrderBy(k => k.Tur)
                .ThenBy(k => k.KategoriAdi)
                .ToListAsync(cancellationToken);
        }

        public async Task<string> IslemOlusturAsync(
            int kullaniciId,
            Harcama model,
            bool tekrarEdenOlsun,
            string? periyot,
            int? islemGunu,
            bool buDonemIsle,
            CancellationToken cancellationToken = default)
        {
            var kategori = await _context.KullanilabilirKategoriAsync(kullaniciId, model.KategoriId, cancellationToken);
            model.KategoriId = kategori?.Id;

            model.Baslik = model.Baslik.Trim();
            model.IslemTuru = model.IslemTuru == "Gelir" ? "Gelir" : "Gider";
            model.Ikon = IkonEslestirmeHelper.EslestirVeyaVarsayilan(model.Ikon, model.Baslik, kategori?.Ikon);
            model.HesaplamaNotu = string.IsNullOrWhiteSpace(model.HesaplamaNotu) ? null : model.HesaplamaNotu.Trim();
            model.KullaniciId = kullaniciId;
            model.Durum = 1;

            if (tekrarEdenOlsun)
            {
                var gun = Math.Clamp(islemGunu ?? model.Tarih.Day, 1, 31);
                var kuralPeriyodu = periyot is "Haftalik" or "Yillik" ? periyot : "Aylik";
                var kural = new TekrarEdenIslem
                {
                    Baslik = model.Baslik,
                    Tutar = model.Tutar,
                    IslemTuru = model.IslemTuru,
                    Periyot = kuralPeriyodu,
                    IslemGunu = gun,
                    SonIslenmeTarihi = TekrarEdenIslemService.IlkIslenmeTarihi(kuralPeriyodu, gun, model.Tarih, buDonemIsle, DateTime.Today),
                    AktifMi = true,
                    Durum = 1,
                    KategoriId = model.KategoriId,
                    KullaniciId = kullaniciId
                };

                _context.TekrarEdenIslemler.Add(kural);
                await _context.SaveChangesAsync(cancellationToken);

                if (buDonemIsle)
                {
                    model.TekrarEdenIslemId = kural.Id;
                    _context.Harcamalar.Add(model);
                    await _context.SaveChangesAsync(cancellationToken);
                }

                return buDonemIsle
                    ? "Sabit tekrar kuralı ve bu dönemki kayıt eklendi."
                    : "Tekrar eden işlem kuralı oluşturuldu.";
            }

            _context.Harcamalar.Add(model);
            await _context.SaveChangesAsync(cancellationToken);
            return model.IslemTuru == "Gelir" ? "Gelir kaydedildi." : "Gider kaydedildi.";
        }

        public Task<Harcama?> IslemGetirAsync(int kullaniciId, int id, CancellationToken cancellationToken = default)
        {
            return _context.Harcamalar
                .FirstOrDefaultAsync(h => h.Id == id && h.KullaniciId == kullaniciId && h.Durum == 1, cancellationToken);
        }

        public async Task<bool> IslemGuncelleAsync(
            int kullaniciId,
            int id,
            Harcama model,
            string? yeniFisResmiYolu,
            CancellationToken cancellationToken = default)
        {
            var mevcut = await _context.Harcamalar
                .FirstOrDefaultAsync(h => h.Id == id && h.KullaniciId == kullaniciId && h.Durum == 1, cancellationToken);

            if (mevcut == null) return false;

            var kategori = await _context.KullanilabilirKategoriAsync(kullaniciId, model.KategoriId, cancellationToken);
            model.KategoriId = kategori?.Id;

            if (!string.IsNullOrWhiteSpace(yeniFisResmiYolu))
                mevcut.FisResmiYolu = yeniFisResmiYolu;

            mevcut.Baslik = model.Baslik.Trim();
            mevcut.IslemTuru = model.IslemTuru == "Gelir" ? "Gelir" : "Gider";
            mevcut.Ikon = IkonEslestirmeHelper.EslestirVeyaVarsayilan(model.Ikon, mevcut.Baslik, kategori?.Ikon);
            mevcut.HesaplamaNotu = string.IsNullOrWhiteSpace(model.HesaplamaNotu) ? null : model.HesaplamaNotu.Trim();
            mevcut.Tutar = model.Tutar;
            mevcut.Tarih = model.Tarih;
            mevcut.KategoriId = model.KategoriId;

            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> IslemSilAsync(int kullaniciId, int id, CancellationToken cancellationToken = default)
        {
            var harcama = await _context.Harcamalar
                .FirstOrDefaultAsync(h => h.Id == id && h.KullaniciId == kullaniciId && h.Durum == 1, cancellationToken);

            if (harcama == null) return false;

            harcama.Durum = 0;
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<(bool Basarili, string Mesaj)> HizliIslemEkleAsync(
            int kullaniciId,
            HizliFinansIslemRequest request,
            CancellationToken cancellationToken = default)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Baslik) || request.Tutar <= 0)
                return (false, "Başlık ve 0'dan büyük tutar zorunludur.");

            var islemTuru = request.IslemTuru == "Gelir" ? "Gelir" : "Gider";
            var tarih = request.Tarih ?? DateTime.Today;
            var kategori = await _context.KullanilabilirKategoriAsync(kullaniciId, request.KategoriId, cancellationToken);

            var ikon = IkonEslestirmeHelper.EslestirVeyaVarsayilan(request.Ikon, request.Baslik, kategori?.Ikon);

            int? tekrarId = null;
            if (request.TekrarEdenOlsun)
            {
                var gun = Math.Clamp(request.IslemGunu ?? tarih.Day, 1, 31);
                var periyot = request.Periyot is "Haftalik" or "Yillik" ? request.Periyot : "Aylik";
                var kural = new TekrarEdenIslem
                {
                    Baslik = request.Baslik.Trim(),
                    Tutar = request.Tutar,
                    IslemTuru = islemTuru,
                    Periyot = periyot,
                    IslemGunu = gun,
                    SonIslenmeTarihi = TekrarEdenIslemService.IlkIslenmeTarihi(periyot, gun, tarih, request.BuDonemIsle, DateTime.Today),
                    AktifMi = true,
                    Durum = 1,
                    KategoriId = kategori?.Id,
                    KullaniciId = kullaniciId
                };
                _context.TekrarEdenIslemler.Add(kural);
                await _context.SaveChangesAsync(cancellationToken);
                tekrarId = kural.Id;
            }

            if (!request.TekrarEdenOlsun || request.BuDonemIsle)
            {
                var harcama = new Harcama
                {
                    Baslik = request.Baslik.Trim(),
                    Tutar = request.Tutar,
                    IslemTuru = islemTuru,
                    Ikon = ikon,
                    HesaplamaNotu = string.IsNullOrWhiteSpace(request.HesaplamaNotu) ? null : request.HesaplamaNotu.Trim(),
                    Tarih = tarih,
                    KategoriId = kategori?.Id,
                    TekrarEdenIslemId = tekrarId,
                    KullaniciId = kullaniciId,
                    Durum = 1
                };
                _context.Harcamalar.Add(harcama);
                await _context.SaveChangesAsync(cancellationToken);
            }

            return (true, islemTuru == "Gelir" ? "Gelir eklendi." : "Gider eklendi.");
        }

        public async Task<(bool Basarili, int Id, string Baslik, string? Hata)> IslemKopyalaAsync(
            int kullaniciId,
            int id,
            CancellationToken cancellationToken = default)
        {
            var kaynak = await _context.Harcamalar
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.Id == id && h.KullaniciId == kullaniciId && h.Durum == 1, cancellationToken);

            if (kaynak == null)
                return (false, 0, string.Empty, "Kayıt bulunamadı.");

            var kopya = new Harcama
            {
                Baslik = kaynak.Baslik,
                Tutar = kaynak.Tutar,
                IslemTuru = kaynak.IslemTuru,
                Ikon = kaynak.Ikon,
                KategoriId = kaynak.KategoriId,
                Tarih = DateTime.Today,
                KullaniciId = kullaniciId,
                Durum = 1
            };

            _context.Harcamalar.Add(kopya);
            await _context.SaveChangesAsync(cancellationToken);
            return (true, kopya.Id, kopya.Baslik, null);
        }

        public async Task<(bool Basarili, int Id, string Baslik, decimal Tutar, string? Hata)> HizliTekrarEkleAsync(
            int kullaniciId,
            HizliTekrarHarcamaRequest request,
            CancellationToken cancellationToken = default)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Baslik) || request.Tutar <= 0)
                return (false, 0, string.Empty, 0m, "Geçersiz harcama.");

            var harcama = new Harcama
            {
                Baslik = request.Baslik.Trim(),
                Tutar = request.Tutar,
                IslemTuru = "Gider",
                Ikon = IkonEslestirmeHelper.EslestirVeyaVarsayilan(request.Ikon, request.Baslik),
                Tarih = DateTime.Today,
                KategoriId = await _context.KullanilabilirKategoriIdAsync(kullaniciId, request.KategoriId, cancellationToken),
                KullaniciId = kullaniciId,
                Durum = 1
            };

            _context.Harcamalar.Add(harcama);
            await _context.SaveChangesAsync(cancellationToken);
            return (true, harcama.Id, harcama.Baslik, harcama.Tutar, null);
        }

        public async Task<(bool Basarili, Kategori? Kategori, string? Hata)> OzelKategoriEkleAsync(
            int kullaniciId,
            OzelKategoriEkleRequest request,
            CancellationToken cancellationToken = default)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.KategoriAdi))
                return (false, null, "Kategori adı zorunludur.");

            var ad = request.KategoriAdi.Trim();
            var tur = request.IslemTuru == "Gelir" ? "Gelir" : "Harcama";
            var ikon = IkonEslestirmeHelper.EslestirVeyaVarsayilan(request.Ikon, ad);
            var renk = string.IsNullOrWhiteSpace(request.Renk) ? (tur == "Gelir" ? "#34d399" : "#60a5fa") : request.Renk.Trim();

            var kategori = new Kategori
            {
                KategoriAdi = ad,
                Tur = tur,
                Ikon = ikon,
                Renk = renk,
                AylikButceLimiti = tur == "Harcama" && request.AylikButceLimiti.HasValue && request.AylikButceLimiti.Value > 0
                    ? request.AylikButceLimiti.Value
                    : null,
                Durum = 1,
                KullaniciId = kullaniciId
            };

            _context.Kategoriler.Add(kategori);
            await _context.SaveChangesAsync(cancellationToken);
            return (true, kategori, null);
        }

        public async Task<bool> OzelKategoriSilAsync(int kullaniciId, int id, CancellationToken cancellationToken = default)
        {
            var kategori = await _context.Kategoriler
                .FirstOrDefaultAsync(k => k.Id == id && k.KullaniciId == kullaniciId && k.Durum == 1, cancellationToken);

            if (kategori == null) return false;

            kategori.Durum = 0;
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<(bool Basarili, string Mesaj)> TekrarEkleAsync(
            int kullaniciId,
            TekrarEdenIslem model,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(model.Baslik) || model.Tutar <= 0)
                return (false, "Geçerli bir başlık ve tutar girin.");

            model.Baslik = model.Baslik.Trim();
            model.IslemTuru = model.IslemTuru == "Gelir" ? "Gelir" : "Gider";
            model.Periyot = model.Periyot is "Haftalik" or "Yillik" ? model.Periyot : "Aylik";
            model.IslemGunu = Math.Clamp(model.IslemGunu, 1, 31);
            model.KategoriId = await _context.KullanilabilirKategoriIdAsync(kullaniciId, model.KategoriId, cancellationToken);
            model.AktifMi = true;
            model.Durum = 1;
            model.KullaniciId = kullaniciId;

            _context.TekrarEdenIslemler.Add(model);
            await _context.SaveChangesAsync(cancellationToken);
            return (true, "Tekrar eden işlem eklendi.");
        }

        public async Task<(bool Basarili, bool AktifMi)> TekrarAktifToggleAsync(
            int kullaniciId,
            int id,
            CancellationToken cancellationToken = default)
        {
            var item = await _context.TekrarEdenIslemler
                .FirstOrDefaultAsync(t => t.Id == id && t.KullaniciId == kullaniciId && t.Durum == 1, cancellationToken);

            if (item == null) return (false, false);

            item.AktifMi = !item.AktifMi;
            if (item.AktifMi) item.SonIslenmeTarihi = TekrarEdenIslemService.DevamTarihi(item, DateTime.Today);
            await _context.SaveChangesAsync(cancellationToken);
            return (true, item.AktifMi);
        }

        public async Task<bool> TekrarSilAsync(int kullaniciId, int id, CancellationToken cancellationToken = default)
        {
            var item = await _context.TekrarEdenIslemler
                .FirstOrDefaultAsync(t => t.Id == id && t.KullaniciId == kullaniciId && t.Durum == 1, cancellationToken);

            if (item == null) return false;

            item.Durum = 0;
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<string?> ButceLimitiGuncelleAsync(
            int kullaniciId,
            int kategoriId,
            decimal? aylikLimit,
            CancellationToken cancellationToken = default)
        {
            var kategori = await _context.Kategoriler
                .FirstOrDefaultAsync(k => k.Id == kategoriId && k.Tur == "Harcama" && k.Durum == 1 && (k.KullaniciId == null || k.KullaniciId == kullaniciId), cancellationToken);

            if (kategori == null) return null;

            decimal? yeniLimit = aylikLimit.HasValue && aylikLimit.Value > 0 ? aylikLimit.Value : null;

            if (kategori.KullaniciId == kullaniciId)
            {
                kategori.AylikButceLimiti = yeniLimit;
            }
            else
            {
                // Ortak kategori: herkesin gördüğü varsayılanı değil, yalnızca bu kullanıcının limitini değiştir
                var kisisel = await _context.KullaniciButceLimitleri
                    .FirstOrDefaultAsync(b => b.KullaniciId == kullaniciId && b.KategoriId == kategoriId, cancellationToken);

                if (kisisel == null)
                {
                    kisisel = new KullaniciButceLimiti { KullaniciId = kullaniciId, KategoriId = kategoriId };
                    _context.KullaniciButceLimitleri.Add(kisisel);
                }

                kisisel.AylikLimit = yeniLimit;
            }

            await _context.SaveChangesAsync(cancellationToken);
            return $"{kategori.KategoriAdi} aylık bütçe limiti güncellendi.";
        }

        public async Task<(bool Basarili, string Mesaj)> HedefEkleAsync(
            int kullaniciId,
            FinansHedef model,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(model.Baslik) || model.HedefTutar <= 0)
                return (false, "Hedef başlığı ve tutarı zorunludur.");

            model.Baslik = model.Baslik.Trim();
            model.BirikenTutar = Math.Max(0, model.BirikenTutar);
            model.Durum = 1;
            model.KullaniciId = kullaniciId;

            _context.FinansHedefleri.Add(model);
            await _context.SaveChangesAsync(cancellationToken);
            return (true, "Yeni birikim hedefi oluşturuldu.");
        }

        public async Task<(bool Basarili, decimal BirikenTutar, decimal HedefTutar, int Yuzde, string? Hata)> HedefParaEkleAsync(
            int kullaniciId,
            int id,
            decimal tutar,
            CancellationToken cancellationToken = default)
        {
            if (tutar <= 0)
                return (false, 0m, 0m, 0, "Geçerli bir tutar girin.");

            var hedef = await _context.FinansHedefleri
                .FirstOrDefaultAsync(f => f.Id == id && f.KullaniciId == kullaniciId && f.Durum == 1, cancellationToken);

            if (hedef == null)
                return (false, 0m, 0m, 0, "Hedef bulunamadı.");

            hedef.BirikenTutar += tutar;
            await _context.SaveChangesAsync(cancellationToken);

            var yuzde = hedef.HedefTutar > 0
                ? Math.Min(100, (int)Math.Round(hedef.BirikenTutar * 100m / hedef.HedefTutar))
                : 0;

            return (true, hedef.BirikenTutar, hedef.HedefTutar, yuzde, null);
        }

        public async Task<bool> HedefSilAsync(int kullaniciId, int id, CancellationToken cancellationToken = default)
        {
            var hedef = await _context.FinansHedefleri
                .FirstOrDefaultAsync(f => f.Id == id && f.KullaniciId == kullaniciId && f.Durum == 1, cancellationToken);

            if (hedef == null) return false;

            hedef.Durum = 0;
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        private IQueryable<Harcama> FiltreliHarcamaSorgusuOlustur(
            int kullaniciId,
            string? islemTuru,
            string? arama,
            int? kategoriId,
            DateTime? baslangic,
            DateTime? bitis)
        {
            var sorgu = _context.Harcamalar
                .AsNoTracking()
                .Include(h => h.Kategori)
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1);

            if (!string.IsNullOrWhiteSpace(islemTuru) && islemTuru is "Gelir" or "Gider")
                sorgu = sorgu.Where(h => h.IslemTuru == islemTuru);

            if (!string.IsNullOrWhiteSpace(arama))
                sorgu = sorgu.Where(h => h.Baslik.Contains(arama.Trim()));

            if (kategoriId.HasValue)
                sorgu = sorgu.Where(h => h.KategoriId == kategoriId.Value);

            if (baslangic.HasValue)
                sorgu = sorgu.Where(h => h.Tarih >= baslangic.Value.Date);

            if (bitis.HasValue)
                sorgu = sorgu.Where(h => h.Tarih <= bitis.Value.Date);

            return sorgu;
        }
    }
}
