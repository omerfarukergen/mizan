using Microsoft.EntityFrameworkCore;
using Mizan.Data;
using Mizan.Models;
using Mizan.Models.ViewModels;

namespace Mizan.Services
{
    public class HaftaService : IHaftaService
    {
        public const int GunSayisi = 14;
        private const int YaklasanSiniri = 6;
        private const int KategoriSiniri = 4;
        private const int RadarOnemEsigi = 8;
        private const string Diger = "Diğer";

        private readonly MizanDbContext _context;
        private readonly ITekrarEdenIslemService _tekrarService;

        public HaftaService(MizanDbContext context, ITekrarEdenIslemService tekrarService)
        {
            _context = context;
            _tekrarService = tekrarService;
        }

        public async Task<HaftaViewModel> HaftaGetirAsync(int kullaniciId, DateTime? acikGun = null, CancellationToken cancellationToken = default)
        {
            await _tekrarService.GünüGelenleriIsleAsync(kullaniciId, cancellationToken);

            var bugun = DateTime.Today;
            var yarin = bugun.AddDays(1);
            var ilkGun = HaftaBasi(bugun);
            var sonrasi = ilkGun.AddDays(GunSayisi);
            // Yaklaşanlar gelecek ayın sonuna kadar bakar
            var ufuk = new DateTime(bugun.Year, bugun.Month, 1).AddMonths(2).AddDays(-1);

            var paraBirimi = await _context.Kullanicilar.AsNoTracking()
                .Where(k => k.Id == kullaniciId).Select(k => k.ParaBirimi).FirstOrDefaultAsync(cancellationToken);

            var gorevler = await _context.Gorevler.AsNoTracking()
                .Include(g => g.AltGorevler)
                .Include(g => g.Kategori)
                .Where(g => g.KullaniciId == kullaniciId && g.Durum == 1 && g.SonTarih != null && g.SonTarih < ufuk.AddDays(1)
                    && (!g.TamamlandiMi || g.SonTarih >= ilkGun))
                .OrderBy(g => g.SonTarih).ThenBy(g => g.Id)
                .ToListAsync(cancellationToken);

            var aliskanliklar = await _context.Aliskanliklar.AsNoTracking()
                .Where(a => a.KullaniciId == kullaniciId && a.Durum == 1)
                .OrderBy(a => a.Id)
                .Select(a => new AliskanlikBugunDto
                {
                    Id = a.Id,
                    Ad = a.Ad,
                    BugunTamamlandi = a.Kayitlar.Any(k => k.TamamlandiMi && k.Tarih == bugun),
                    SonYediGun = a.Kayitlar.Count(k => k.TamamlandiMi && k.Tarih > bugun.AddDays(-7) && k.Tarih <= bugun)
                })
                .ToListAsync(cancellationToken);

            var kurallar = await _context.TekrarEdenIslemler.AsNoTracking()
                .Where(t => t.KullaniciId == kullaniciId && t.Durum == 1 && t.AktifMi)
                .ToListAsync(cancellationToken);

            var kayitlar = await KayitlariGetirAsync(kullaniciId, kurallar, ilkGun, bugun, ufuk, cancellationToken);

            return new HaftaViewModel
            {
                Bugun = bugun,
                AcikGun = acikGun is { } a && a.Date >= ilkGun && a.Date < sonrasi ? a.Date : bugun,
                ParaBirimi = string.IsNullOrWhiteSpace(paraBirimi) ? "₺" : paraBirimi,
                Gunler = Enumerable.Range(0, GunSayisi).Select(i => ilkGun.AddDays(i)).Select(gun => new HaftaGunu
                {
                    Tarih = gun,
                    Isler = gorevler.Where(g => g.SonTarih!.Value.Date == gun)
                        .OrderBy(g => g.TamamlandiMi).ThenByDescending(g => g.Oncelik == "Yuksek").ThenBy(g => g.Id).ToList(),
                    Kayitlar = kayitlar.Where(k => k.Tarih == gun).ToList()
                }).ToList(),
                Gecikenler = gorevler.Where(g => !g.TamamlandiMi && g.SonTarih < bugun).ToList(),
                // Şeritteki işler kendi gününde durur; buraya yalnız şeridin sonrasına düşenler girer
                Yaklasanlar = kayitlar.Where(k => k.Tarih > bugun)
                    .Concat(gorevler.Where(g => !g.TamamlandiMi && g.SonTarih >= sonrasi)
                        .Select(g => new HaftaOgesi { Tur = OgeTuru.Is, Tarih = g.SonTarih!.Value.Date, Baslik = g.Baslik, Url = $"/Gorev/Duzenle/{g.Id}" }))
                    .OrderBy(k => k.Tarih)
                    .Take(YaklasanSiniri)
                    .ToList(),
                Aliskanliklar = aliskanliklar,
                Pay = await PayHesaplaAsync(kullaniciId, kurallar, bugun, cancellationToken),
                Kapanis = await _context.GunSonuOzetleri.AsNoTracking()
                    .FirstOrDefaultAsync(g => g.KullaniciId == kullaniciId && g.Tarih == bugun, cancellationToken),
                OdakDakika = await _context.OdakOturumlari.AsNoTracking()
                    .Where(o => o.KullaniciId == kullaniciId && o.BaslangicZamani >= bugun && o.BaslangicZamani < yarin)
                    .SumAsync(o => (int?)o.SureDakika, cancellationToken) ?? 0,
                TarihsizGorevSayisi = await _context.Gorevler
                    .CountAsync(g => g.KullaniciId == kullaniciId && g.Durum == 1 && !g.TamamlandiMi && g.SonTarih == null, cancellationToken),
                GelenKutusuSayisi = await _context.GelenKutusu
                    .CountAsync(g => g.KullaniciId == kullaniciId && g.Durum == 1 && !g.IslendiMi, cancellationToken)
            };
        }

        /// <summary>Takvim: verilen günün ayı, tam haftalar halinde.</summary>
        public async Task<AyViewModel> AyGetirAsync(int kullaniciId, DateTime gun, CancellationToken cancellationToken = default)
        {
            var bugun = DateTime.Today;
            var ayBasi = new DateTime(gun.Year, gun.Month, 1);
            var aySonu = ayBasi.AddMonths(1).AddDays(-1);
            var ilkGun = HaftaBasi(ayBasi);
            var sonGun = HaftaBasi(aySonu).AddDays(6);
            var bitis = sonGun.AddDays(1);

            var gorevler = await _context.Gorevler.AsNoTracking()
                .Include(g => g.AltGorevler)
                .Include(g => g.Kategori)
                .Where(g => g.KullaniciId == kullaniciId && g.Durum == 1 && g.SonTarih >= ilkGun && g.SonTarih < bitis)
                .OrderBy(g => g.TamamlandiMi).ThenByDescending(g => g.Oncelik == "Yuksek").ThenBy(g => g.Id)
                .ToListAsync(cancellationToken);

            var notlar = await _context.Notlar.AsNoTracking()
                .Where(n => n.KullaniciId == kullaniciId && n.Durum == 1 && n.GuncellemeTarihi >= ilkGun && n.GuncellemeTarihi < bitis)
                .OrderByDescending(n => n.GuncellemeTarihi)
                .Select(n => new GunNotu(n.Id, n.Baslik, n.GuncellemeTarihi))
                .ToListAsync(cancellationToken);

            var kurallar = await _context.TekrarEdenIslemler.AsNoTracking()
                .Where(t => t.KullaniciId == kullaniciId && t.Durum == 1 && t.AktifMi)
                .ToListAsync(cancellationToken);

            var kayitlar = await KayitlariGetirAsync(kullaniciId, kurallar, ilkGun, bugun, sonGun, cancellationToken);

            return new AyViewModel
            {
                Bugun = bugun,
                AyBasi = ayBasi,
                Gun = gun.Date,
                Gunler = Enumerable.Range(0, (bitis - ilkGun).Days).Select(i => ilkGun.AddDays(i)).Select(t => new HaftaGunu
                {
                    Tarih = t,
                    Isler = gorevler.Where(g => g.SonTarih!.Value.Date == t).ToList(),
                    Kayitlar = kayitlar.Where(k => k.Tarih == t).ToList(),
                    Notlar = notlar.Where(n => n.Tarih.Date == t).ToList()
                }).ToList(),
                Yaklasanlar = kayitlar.Where(k => k.Tarih > bugun && k.Tarih >= ayBasi && k.Tarih <= aySonu).ToList(),
                OdakDakika = await _context.OdakOturumlari.AsNoTracking()
                    .Where(o => o.KullaniciId == kullaniciId && o.BaslangicZamani >= gun.Date && o.BaslangicZamani < gun.Date.AddDays(1))
                    .SumAsync(o => (int?)o.SureDakika, cancellationToken) ?? 0
            };
        }

        /// <summary>Haftalar pazartesi başlar.</summary>
        internal static DateTime HaftaBasi(DateTime gun) => gun.Date.AddDays(-(((int)gun.DayOfWeek + 6) % 7));

        public async Task<MenuSayilari> MenuSayilariAsync(int kullaniciId, CancellationToken cancellationToken = default)
        {
            var yarin = DateTime.Today.AddDays(1);
            return await _context.Gorevler
                .Where(g => g.KullaniciId == kullaniciId && g.Durum == 1 && !g.TamamlandiMi)
                .GroupBy(g => 1)
                .Select(x => new MenuSayilari(x.Count(g => g.SonTarih < yarin), x.Count()))
                .FirstOrDefaultAsync(cancellationToken) ?? new MenuSayilari(0, 0);
        }

        private async Task<List<HaftaOgesi>> KayitlariGetirAsync(
            int kullaniciId, List<TekrarEdenIslem> kurallar, DateTime ilkGun, DateTime bugun, DateTime ufuk, CancellationToken cancellationToken)
        {
            var bitis = ufuk.AddDays(1);

            var harcamalar = await _context.Harcamalar.AsNoTracking()
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1 && h.Tarih >= ilkGun && h.Tarih < bitis)
                .Select(h => new HaftaOgesi
                {
                    Tur = h.IslemTuru == "Gelir" ? OgeTuru.Gelir : h.TekrarEdenIslemId != null ? OgeTuru.SabitOdeme : OgeTuru.Gider,
                    Tarih = h.Tarih.Date,
                    Baslik = h.Baslik,
                    Aciklama = h.TekrarEdenIslemId == null && h.Kategori != null ? h.Kategori.KategoriAdi : null,
                    Tutar = h.IslemTuru == "Gelir" ? h.Tutar : -h.Tutar,
                    Url = "/Harcama/Duzenle/" + h.Id
                })
                .ToListAsync(cancellationToken);

            var onemliGunler = await _context.OnemliGunler.AsNoTracking()
                .Where(o => o.KullaniciId == kullaniciId && o.Durum == 1 && o.HedefTarih >= ilkGun && o.HedefTarih < bitis)
                .Select(o => new HaftaOgesi { Tur = OgeTuru.OnemliGun, Tarih = o.HedefTarih.Date, Baslik = o.Baslik, Aciklama = o.Aciklama, OnemliGunId = o.Id })
                .ToListAsync(cancellationToken);

            var sonBasvurular = await _context.RadarOgeleri.AsNoTracking()
                .Where(r => r.KullaniciId == kullaniciId && r.SonTarihTahmini >= ilkGun && r.SonTarihTahmini < bitis
                    && (r.KaydedildiMi || r.OnemPuani >= RadarOnemEsigi))
                .Select(r => new HaftaOgesi
                {
                    Tur = OgeTuru.SonBasvuru,
                    Tarih = r.SonTarihTahmini!.Value.Date,
                    Baslik = r.Baslik,
                    Aciklama = "Radar, tahmini son gün",
                    Url = r.Link
                })
                .ToListAsync(cancellationToken);

            var odemeler = kurallar.SelectMany(t => TekrarEdenIslemService.GelecekVadeler(t, bugun, ufuk).Where(vade => vade >= ilkGun).Select(vade => new HaftaOgesi
            {
                Tur = t.IslemTuru == "Gelir" ? OgeTuru.Gelir : OgeTuru.SabitOdeme,
                Tarih = vade,
                Baslik = t.Baslik,
                Tutar = t.IslemTuru == "Gelir" ? t.Tutar : -t.Tutar,
                Url = "/Harcama/Index?tab=tekrar"
            }));

            return onemliGunler.Concat(sonBasvurular).Concat(odemeler).Concat(harcamalar).OrderBy(k => k.Tarih).ToList();
        }

        private async Task<GunlukPay> PayHesaplaAsync(
            int kullaniciId, List<TekrarEdenIslem> kurallar, DateTime bugun, CancellationToken cancellationToken)
        {
            var ayBasi = new DateTime(bugun.Year, bugun.Month, 1);
            var gelir = SonrakiGelir(kurallar, bugun);
            var bitis = gelir?.Vade ?? ayBasi.AddMonths(1);

            // Yeni aya geçildiğinde önceki gelirden kalan para sıfırlanmasın diye son gelir gününden başlar
            var baslangic = gelir is { } g ? TekrarEdenIslemService.OncekiVade(g.Kural, g.Vade) : ayBasi;
            if (baslangic > ayBasi) baslangic = ayBasi;

            var hareketler = await _context.Harcamalar.AsNoTracking()
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1 && h.Tarih >= baslangic && h.Tarih < bitis)
                // Kirası "Diğer"de duran kullanıcı en büyük giderini adıyla görsün diye sabit ödeme kendi adını kullanır
                .Select(h => new Hareket(h.Tarih, h.IslemTuru == "Gelir" ? h.Tutar : -h.Tutar,
                    h.Kategori != null && h.Kategori.KategoriAdi != Diger ? h.Kategori.KategoriAdi : h.TekrarEdenIslemId != null ? h.Baslik : null))
                .ToListAsync(cancellationToken);

            return PayHesapla(kurallar, hareketler, gelir?.Vade, bitis, bugun);
        }

        internal readonly record struct Hareket(DateTime Tarih, decimal Tutar, string? Kategori = null);

        internal static (TekrarEdenIslem Kural, DateTime Vade)? SonrakiGelir(IEnumerable<TekrarEdenIslem> kurallar, DateTime bugun) =>
            kurallar.Where(t => t.IslemTuru == "Gelir")
                .SelectMany(t => TekrarEdenIslemService.GelecekVadeler(t, bugun.AddDays(1), bugun.AddYears(1)).Take(1).Select(v => ((TekrarEdenIslem, DateTime)?)(t, v)))
                .OrderBy(x => x!.Value.Item2)
                .FirstOrDefault();

        /// <summary>
        /// Eldeki: bugüne kadarki gelir eksi gider. Beklenen: gelir gününden önceki sabit ödemeler ve ileri tarihli giderler.
        /// </summary>
        internal static GunlukPay PayHesapla(
            IEnumerable<TekrarEdenIslem> kurallar, IReadOnlyCollection<Hareket> hareketler, DateTime? gelirTarihi, DateTime bitis, DateTime bugun)
        {
            var yarin = bugun.AddDays(1);
            var sabitler = kurallar.Where(t => t.IslemTuru != "Gelir")
                .Sum(t => TekrarEdenIslemService.GelecekVadeler(t, yarin, bitis.AddDays(-1)).Count() * t.Tutar);

            var bugunluk = hareketler.Where(h => h.Tarih < yarin).ToList();

            return new GunlukPay
            {
                GelirTarihi = gelirTarihi,
                GunSayisi = (bitis - bugun).Days,
                Eldeki = bugunluk.Sum(h => h.Tutar),
                BeklenenOdemeler = sabitler - hareketler.Where(h => h.Tarih >= yarin && h.Tutar < 0).Sum(h => h.Tutar),
                KayitVar = hareketler.Count > 0,
                Dagilim = Dagit(bugunluk.Where(h => h.Tutar < 0))
            };
        }

        /// <summary>Büyük kategoriler kendi adıyla, kalanı ve kategorisizler "Diğer" olarak.</summary>
        private static List<KategoriPayi> Dagit(IEnumerable<Hareket> giderler)
        {
            var paylar = giderler.GroupBy(h => h.Kategori)
                .Select(x => new KategoriPayi(x.Key ?? "", -x.Sum(h => h.Tutar)))
                .OrderByDescending(p => p.Tutar)
                .ToList();

            var adlilar = paylar.Where(p => p.Ad is not ("" or Diger)).Take(KategoriSiniri).ToList();
            var diger = paylar.Except(adlilar).Sum(p => p.Tutar);
            if (diger > 0) adlilar.Add(new KategoriPayi(Diger, diger));
            return adlilar;
        }
    }
}
