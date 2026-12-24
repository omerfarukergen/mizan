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

        public async Task<ParaOzetViewModel> OzetAsync(int kullaniciId, DateTime? ay, bool gelirMi, CancellationToken cancellationToken = default)
        {
            await _tekrarService.GünüGelenleriIsleAsync(kullaniciId, cancellationToken);

            var bugun = DateTime.Today;
            var buAy = new DateTime(bugun.Year, bugun.Month, 1);
            var ilkAy = buAy.AddMonths(-5);
            var seciliAy = ay is { } istenen && istenen >= ilkAy && istenen < buAy ? new DateTime(istenen.Year, istenen.Month, 1) : buAy;
            var kayitlar = _context.Harcamalar.AsNoTracking().Where(h => h.KullaniciId == kullaniciId && h.Durum == 1);

            // Altı ayın çubukları ve en eski ayın bir öncesiyle karşılaştırması aynı toplamlardan çıkar
            var toplamlar = await kayitlar
                .Where(h => h.Tarih >= ilkAy.AddMonths(-1) && h.Tarih < buAy.AddMonths(1))
                .GroupBy(h => new { h.Tarih.Year, h.Tarih.Month, Gelir = h.IslemTuru == "Gelir", h.KategoriId })
                .Select(g => new { g.Key.Year, g.Key.Month, g.Key.Gelir, g.Key.KategoriId, Tutar = g.Sum(h => h.Tutar) })
                .ToListAsync(cancellationToken);

            decimal Toplam(DateTime a, bool gelir) => toplamlar.Where(t => t.Year == a.Year && t.Month == a.Month && t.Gelir == gelir).Sum(t => t.Tutar);
            Dictionary<int, decimal> Dagilim(DateTime a) => toplamlar
                .Where(t => t.Year == a.Year && t.Month == a.Month && t.Gelir == gelirMi)
                .ToDictionary(t => t.KategoriId ?? 0, t => t.Tutar);

            var aylar = Enumerable.Range(0, 6).Select(i => ilkAy.AddMonths(i)).Select(a => new AyToplami(a, Toplam(a, true), Toplam(a, false))).ToList();
            var gecenAy = Dagilim(seciliAy.AddMonths(-1));

            var ayinKayitlari = await kayitlar
                .Include(h => h.Kategori)
                .Where(h => h.Tarih >= seciliAy && h.Tarih < seciliAy.AddMonths(1) && (h.IslemTuru == "Gelir") == gelirMi)
                .OrderByDescending(h => h.Tarih).ThenByDescending(h => h.Id)
                .ToListAsync(cancellationToken);
            var kategoriler = ayinKayitlari.Where(h => h.Kategori != null).Select(h => h.Kategori!).DistinctBy(k => k.Id).ToDictionary(k => k.Id);

            var sonGun = seciliAy == buAy ? bugun.Day : DateTime.DaysInMonth(seciliAy.Year, seciliAy.Month);
            var harcananGun = ayinKayitlari.Select(h => h.Tarih.Day).Where(g => g <= sonGun).Distinct().Count();

            // Sabit ödemeler zaten kendiliğinden eklenir, burada yalnız elle tekrar girilenler var
            var elleGirilenler = await kayitlar
                .Include(h => h.Kategori)
                .Where(h => h.IslemTuru != "Gelir" && h.TekrarEdenIslemId == null)
                .OrderByDescending(h => h.Tarih).ThenByDescending(h => h.Id)
                .Take(100)
                .ToListAsync(cancellationToken);

            return new ParaOzetViewModel
            {
                GelirMi = gelirMi,
                Aylar = aylar,
                Secili = aylar.Single(a => a.Ay == seciliAy),
                Kategoriler = Dagilim(seciliAy)
                    .Select(d => new KategoriToplami(kategoriler.GetValueOrDefault(d.Key), d.Value, gecenAy.GetValueOrDefault(d.Key)))
                    .OrderByDescending(k => k.Tutar).ToList(),
                SonHareketler = ayinKayitlari.Take(5).ToList(),
                EnBuyuk = ayinKayitlari.MaxBy(h => h.Tutar),
                HarcamasizGun = sonGun - harcananGun,
                TasarrufHedefi = await TasarrufHedefiAsync(kullaniciId, cancellationToken),
                Sabitler = (await SabitleriGetirAsync(kullaniciId, cancellationToken)).Where(s => s.Islem.AktifMi).Take(4).ToList(),
                Hedefler = await HedefleriGetirAsync(kullaniciId, cancellationToken),
                SikGiderler = elleGirilenler
                    .GroupBy(h => h.Baslik.Trim(), StringComparer.OrdinalIgnoreCase)
                    .Where(g => g.Count() > 1)
                    .OrderByDescending(g => g.Count())
                    .Take(4).Select(g => g.First()).ToList()
            };
        }

        public async Task<HareketlerViewModel> HareketlerAsync(int kullaniciId, HareketFiltresi filtre, int sayfa, CancellationToken cancellationToken = default)
        {
            const int sayfaBoyu = 40;
            await _tekrarService.GünüGelenleriIsleAsync(kullaniciId, cancellationToken);

            var sorgu = Filtrele(kullaniciId, filtre);
            var toplamlar = await sorgu
                .GroupBy(h => h.IslemTuru == "Gelir")
                .Select(g => new { Gelir = g.Key, Tutar = g.Sum(h => h.Tutar), Adet = g.Count() })
                .ToListAsync(cancellationToken);
            var adet = toplamlar.Sum(t => t.Adet);
            sayfa = Math.Clamp(sayfa, 1, Math.Max(1, (adet + sayfaBoyu - 1) / sayfaBoyu));

            return new HareketlerViewModel
            {
                Filtre = filtre,
                Gelir = toplamlar.Where(t => t.Gelir).Sum(t => t.Tutar),
                Gider = toplamlar.Where(t => !t.Gelir).Sum(t => t.Tutar),
                Kayitlar = new PagedListViewModel<Harcama>
                {
                    Items = await sorgu.OrderByDescending(h => h.Tarih).ThenByDescending(h => h.Id)
                        .Skip((sayfa - 1) * sayfaBoyu).Take(sayfaBoyu).ToListAsync(cancellationToken),
                    CurrentPage = sayfa,
                    PageSize = sayfaBoyu,
                    TotalCount = adet
                },
                Kategoriler = await _context.Kategoriler.AsNoTracking()
                    .Where(k => _context.Harcamalar.Any(h => h.KategoriId == k.Id && h.KullaniciId == kullaniciId && h.Durum == 1))
                    .OrderBy(k => k.KategoriAdi)
                    .ToListAsync(cancellationToken)
            };
        }

        public async Task<SabitOdemelerViewModel> SabitlerAsync(int kullaniciId, CancellationToken cancellationToken = default)
        {
            await _tekrarService.GünüGelenleriIsleAsync(kullaniciId, cancellationToken);
            var odemeler = await SabitleriGetirAsync(kullaniciId, cancellationToken);

            decimal Aylik(bool gelir) => odemeler
                .Where(o => o.Islem.AktifMi && o.Islem.IslemTuru == "Gelir" == gelir)
                .Sum(o => o.Islem.Periyot switch { "Haftalik" => o.Islem.Tutar * 4m, "Yillik" => o.Islem.Tutar / 12m, _ => o.Islem.Tutar });

            return new SabitOdemelerViewModel
            {
                Odemeler = odemeler,
                AylikGelir = Math.Round(Aylik(true), 2),
                AylikGider = Math.Round(Aylik(false), 2),
                Kategoriler = await FinansKategorileriniGetirAsync(kullaniciId, cancellationToken)
            };
        }

        public async Task<ButceViewModel> ButceAsync(int kullaniciId, CancellationToken cancellationToken = default)
        {
            await _tekrarService.GünüGelenleriIsleAsync(kullaniciId, cancellationToken);

            var buAy = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var harcanan = await _context.Harcamalar.AsNoTracking()
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1 && h.IslemTuru != "Gelir" && h.KategoriId != null
                            && h.Tarih >= buAy && h.Tarih < buAy.AddMonths(1))
                .GroupBy(h => h.KategoriId!.Value)
                .Select(g => new { g.Key, Tutar = g.Sum(h => h.Tutar) })
                .ToDictionaryAsync(g => g.Key, g => g.Tutar, cancellationToken);

            var limitler = await _context.KullaniciButceLimitleri.AsNoTracking()
                .Where(b => b.KullaniciId == kullaniciId)
                .ToDictionaryAsync(b => b.KategoriId, b => b.AylikLimit, cancellationToken);

            var kategoriler = await FinansKategorileriniGetirAsync(kullaniciId, cancellationToken);
            return new ButceViewModel
            {
                Kategoriler = kategoriler.Where(k => k.Tur == "Harcama")
                    .Select(k => new KategoriButcesi(k, limitler.TryGetValue(k.Id, out var limit) ? limit : k.AylikButceLimiti, harcanan.GetValueOrDefault(k.Id)))
                    .ToList(),
                Kendi = kategoriler.Where(k => k.KullaniciId != null).ToList(),
                Hedefler = await HedefleriGetirAsync(kullaniciId, cancellationToken),
                TasarrufHedefi = await TasarrufHedefiAsync(kullaniciId, cancellationToken)
            };
        }

        private async Task<List<SabitOdeme>> SabitleriGetirAsync(int kullaniciId, CancellationToken cancellationToken)
        {
            var kurallar = await _context.TekrarEdenIslemler.AsNoTracking()
                .Include(t => t.Kategori)
                .Where(t => t.KullaniciId == kullaniciId && t.Durum == 1)
                .ToListAsync(cancellationToken);

            return kurallar
                .Select(t => new SabitOdeme(t, _tekrarService.SonrakiTarihiHesapla(t, DateTime.Today)))
                .OrderBy(s => s.Sonraki).ThenBy(s => s.Islem.Baslik).ToList();
        }

        private Task<List<FinansHedef>> HedefleriGetirAsync(int kullaniciId, CancellationToken cancellationToken) =>
            _context.FinansHedefleri.AsNoTracking()
                .Where(f => f.KullaniciId == kullaniciId && f.Durum == 1)
                .OrderBy(f => f.HedefTarih ?? DateTime.MaxValue)
                .ToListAsync(cancellationToken);

        private Task<decimal?> TasarrufHedefiAsync(int kullaniciId, CancellationToken cancellationToken) =>
            _context.Kullanicilar.Where(k => k.Id == kullaniciId).Select(k => k.AylikTasarrufHedefi).FirstOrDefaultAsync(cancellationToken);

        public async Task<(byte[] Icerik, string DosyaAdi)> CsvOlusturAsync(
            int kullaniciId,
            HareketFiltresi filtre,
            CancellationToken cancellationToken = default)
        {
            var sorgu = Filtrele(kullaniciId, filtre);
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

        private IQueryable<Harcama> Filtrele(int kullaniciId, HareketFiltresi filtre)
        {
            var sorgu = _context.Harcamalar
                .AsNoTracking()
                .Include(h => h.Kategori)
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1);

            if (filtre.IslemTuru is "Gelir" or "Gider")
                sorgu = sorgu.Where(h => h.IslemTuru == filtre.IslemTuru);

            if (!string.IsNullOrWhiteSpace(filtre.Arama))
                sorgu = sorgu.Where(h => h.Baslik.Contains(filtre.Arama.Trim()));

            if (filtre.KategoriId.HasValue)
                sorgu = sorgu.Where(h => h.KategoriId == filtre.KategoriId);

            if (filtre.Baslangic is { } baslangic)
                sorgu = sorgu.Where(h => h.Tarih >= baslangic.Date);

            if (filtre.Bitis is { } bitis)
                sorgu = sorgu.Where(h => h.Tarih < bitis.Date.AddDays(1));

            return sorgu;
        }
    }
}
