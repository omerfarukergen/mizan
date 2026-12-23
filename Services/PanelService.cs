using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Mizan.Controllers;
using Mizan.Data;
using Mizan.Models;
using Mizan.Models.ViewModels;

namespace Mizan.Services
{
    public class PanelService : IPanelService
    {
        private readonly MizanDbContext _context;
        private readonly IAsistanService _asistanService;
        private readonly ITekrarEdenIslemService _tekrarService;

        public PanelService(
            MizanDbContext context,
            IAsistanService asistanService,
            ITekrarEdenIslemService tekrarService)
        {
            _context = context;
            _asistanService = asistanService;
            _tekrarService = tekrarService;
        }

        public async Task<AjandaIndexViewModel> PanelVerisiGetirAsync(
            int kullaniciId,
            string? fallbackAdSoyad,
            CancellationToken cancellationToken = default)
        {
            await _tekrarService.GünüGelenleriIsleAsync(kullaniciId, cancellationToken);

            var kullanici = await _context.Kullanicilar
                .AsNoTracking()
                .FirstOrDefaultAsync(k => k.Id == kullaniciId, cancellationToken);
            var paraBirimi = string.IsNullOrWhiteSpace(kullanici?.ParaBirimi) ? "₺" : kullanici!.ParaBirimi;

            var simdi = DateTime.Now;
            var bugun = DateTime.Today;
            var yarin = bugun.AddDays(1);
            var ayBasi = new DateTime(simdi.Year, simdi.Month, 1);
            var sonrakiAyBasi = ayBasi.AddMonths(1);

            var selamlama = simdi.Hour switch
            {
                >= 5 and < 12 => "Günaydın",
                >= 12 and < 18 => "İyi günler",
                _ => "İyi akşamlar"
            };

            var onemliGunler = await _context.OnemliGunler
                .AsNoTracking()
                .Where(o => o.KullaniciId == kullaniciId && o.Durum == 1 && o.HedefTarih >= bugun)
                .OrderByDescending(o => o.SabitlendiMi)
                .ThenBy(o => o.HedefTarih)
                .Take(6)
                .ToListAsync(cancellationToken);

            var bugununKapanisi = await _context.GunSonuOzetleri
                .AsNoTracking()
                .FirstOrDefaultAsync(g => g.KullaniciId == kullaniciId && g.Tarih == bugun, cancellationToken);

            var yerImleri = await _context.YerImleri
                .AsNoTracking()
                .Where(y => y.KullaniciId == kullaniciId && y.Durum == 1)
                .OrderBy(y => y.Sira)
                .ThenBy(y => y.Id)
                .ToListAsync(cancellationToken);

            var aliskanliklar = await _context.Aliskanliklar
                .AsNoTracking()
                .Include(a => a.Kayitlar)
                .Where(a => a.KullaniciId == kullaniciId && a.Durum == 1)
                .OrderBy(a => a.Id)
                .ToListAsync(cancellationToken);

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
                .Take(3)
                .ToListAsync(cancellationToken);

            var bugunkuGorevler = await _context.Gorevler
                .AsNoTracking()
                .Include(g => g.Kategori)
                .Include(g => g.NotKaydi)
                .Include(g => g.AltGorevler)
                .Where(g => g.KullaniciId == kullaniciId && g.Durum == 1)
                .OrderBy(g => g.TamamlandiMi)
                .ThenBy(g => g.SonTarih ?? DateTime.MaxValue)
                .Take(8)
                .ToListAsync(cancellationToken);

            var bugunTumGorevler = await _context.Gorevler
                .AsNoTracking()
                .Where(g => g.KullaniciId == kullaniciId && g.Durum == 1 && (g.SonTarih == null || g.SonTarih <= yarin))
                .Select(g => g.TamamlandiMi)
                .ToListAsync(cancellationToken);

            var bekleyenGorevSayisi = await _context.Gorevler
                .AsNoTracking()
                .CountAsync(g => g.KullaniciId == kullaniciId && g.Durum == 1 && !g.TamamlandiMi, cancellationToken);

            var sonHarcamalar = await _context.Harcamalar
                .AsNoTracking()
                .Include(h => h.Kategori)
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1)
                .OrderByDescending(h => h.Tarih)
                .ThenByDescending(h => h.Id)
                .Take(5)
                .ToListAsync(cancellationToken);

            var buAyFinans = await _context.Harcamalar
                .AsNoTracking()
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1 && h.Tarih >= ayBasi && h.Tarih < sonrakiAyBasi)
                .Select(h => new { h.IslemTuru, h.Tutar })
                .ToListAsync(cancellationToken);

            var buAyGelir = buAyFinans.Where(x => x.IslemTuru == "Gelir").Sum(x => x.Tutar);
            var buAyGider = buAyFinans.Where(x => x.IslemTuru != "Gelir").Sum(x => x.Tutar);

            var tekrarEdenler = await _context.TekrarEdenIslemler
                .AsNoTracking()
                .Include(t => t.Kategori)
                .Where(t => t.KullaniciId == kullaniciId && t.Durum == 1 && t.AktifMi)
                .ToListAsync(cancellationToken);

            var yaklasanSabitler = tekrarEdenler
                .Select(t =>
                {
                    var sonraki = _tekrarService.SonrakiTarihiHesapla(t, bugun);
                    return new TekrarEdenIslemKartDto
                    {
                        Islem = t,
                        SonrakiTarih = sonraki,
                        KalanGun = Math.Max(0, (sonraki - bugun).Days)
                    };
                })
                .OrderBy(x => x.KalanGun)
                .Take(4)
                .ToList();

            decimal sabitGelir = tekrarEdenler
                .Where(t => t.IslemTuru == "Gelir")
                .Sum(t => t.Periyot == "Haftalik" ? t.Tutar * 4m : t.Periyot == "Yillik" ? t.Tutar / 12m : t.Tutar);
            decimal sabitGider = tekrarEdenler
                .Where(t => t.IslemTuru != "Gelir")
                .Sum(t => t.Periyot == "Haftalik" ? t.Tutar * 4m : t.Periyot == "Yillik" ? t.Tutar / 12m : t.Tutar);

            var bugunkuOdakDakika = await _context.OdakOturumlari
                .AsNoTracking()
                .Where(o => o.KullaniciId == kullaniciId && o.BaslangicZamani >= bugun && o.BaslangicZamani < yarin)
                .SumAsync(o => (int?)o.SureDakika, cancellationToken) ?? 0;

            var radarOneCikanlar = await _context.RadarOgeleri
                .AsNoTracking()
                .Where(r => r.KullaniciId == kullaniciId && !r.OkunduMu)
                .OrderByDescending(r => r.OnemPuani)
                .ThenByDescending(r => r.YayinTarihi)
                .Take(3)
                .ToListAsync(cancellationToken);

            return new AjandaIndexViewModel
            {
                Bugun = bugun,
                Selamlama = selamlama,
                KullaniciAdSoyad = kullanici?.AdSoyad ?? fallbackAdSoyad ?? "Kullanıcı",
                ParaBirimi = paraBirimi,
                BekleyenGorevSayisi = bekleyenGorevSayisi,
                BugunToplamGorev = bugunTumGorevler.Count,
                BugunTamamlananGorev = bugunTumGorevler.Count(t => t),
                BuAyGelir = buAyGelir,
                BuAyGider = buAyGider,
                AylikToplamHarcama = buAyGider,
                SabitKalanButce = sabitGelir - sabitGider,
                BugunkuOdakDakika = bugunkuOdakDakika,
                EnYuksekAliskanlikSerisi = bugununAliskanliklari.Any() ? bugununAliskanliklari.Max(a => a.GuncelSeri) : 0,
                BugunTamamlananAliskanlik = bugununAliskanliklari.Count(a => a.BugunTamamlandi),
                ToplamAliskanlik = bugununAliskanliklari.Count,
                BugununAliskanliklari = bugununAliskanliklari,
                OnemliGunler = onemliGunler,
                YerImleri = yerImleri,
                YaklasanSabitler = yaklasanSabitler,
                BugununKapanisi = bugununKapanisi,
                SabitNotlar = sabitNotlar,
                BugunkuGorevler = bugunkuGorevler,
                SonHarcamalar = sonHarcamalar,
                RadarOneCikanlar = radarOneCikanlar
            };
        }

        public async Task<object> HizliAraAsync(int kullaniciId, string? q, CancellationToken cancellationToken = default)
        {
            var aranan = (q ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(aranan))
            {
                return new { notlar = Array.Empty<object>(), gorevler = Array.Empty<object>(), harcamalar = Array.Empty<object>() };
            }

            var notlar = await _context.Notlar
                .AsNoTracking()
                .Where(n => n.KullaniciId == kullaniciId && n.Durum == 1 &&
                    (n.Baslik.Contains(aranan) || (n.Icerik != null && n.Icerik.Contains(aranan))))
                .OrderByDescending(n => n.GuncellemeTarihi)
                .Take(5)
                .Select(n => new { id = n.Id, baslik = n.Baslik, url = $"/Not/Duzenle/{n.Id}", altBilgi = "Not" })
                .ToListAsync(cancellationToken);

            var gorevler = await _context.Gorevler
                .AsNoTracking()
                .Where(g => g.KullaniciId == kullaniciId && g.Durum == 1 &&
                    (g.Baslik.Contains(aranan) || (g.Aciklama != null && g.Aciklama.Contains(aranan))))
                .OrderBy(g => g.TamamlandiMi)
                .Take(5)
                .Select(g => new { id = g.Id, baslik = g.Baslik, url = $"/Gorev/Duzenle/{g.Id}", altBilgi = g.TamamlandiMi ? "Görev · Tamamlandı" : "Görev · Aktif" })
                .ToListAsync(cancellationToken);

            var harcamalar = await _context.Harcamalar
                .AsNoTracking()
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1 && h.Baslik.Contains(aranan))
                .OrderByDescending(h => h.Tarih)
                .Take(5)
                .Select(h => new { id = h.Id, baslik = h.Baslik, url = $"/Harcama/Duzenle/{h.Id}", altBilgi = $"{h.Tutar:N2}" })
                .ToListAsync(cancellationToken);

            return new { notlar, gorevler, harcamalar };
        }

        public async Task<object> AsistanaSorAsync(int kullaniciId, string mesaj, CancellationToken cancellationToken = default)
        {
            var mesajMetni = mesaj.Trim();

            _context.AjandaMesajlari.Add(new AjandaMesaji
            {
                Icerik = mesajMetni,
                Gonderen = "Kullanici",
                Tarih = DateTime.Now,
                KullaniciId = kullaniciId
            });

            var yanit = await _asistanService.MesajAnalizEtAsync(mesajMetni, kullaniciId, cancellationToken);

            _context.AjandaMesajlari.Add(new AjandaMesaji
            {
                Icerik = yanit.YanitMetni,
                Gonderen = "Asistan",
                Tarih = DateTime.Now.AddMilliseconds(50),
                KullaniciId = kullaniciId
            });

            await _context.SaveChangesAsync(cancellationToken);

            return new
            {
                success = true,
                niyetTipi = yanit.NiyetTipi,
                yanitMetni = yanit.YanitMetni,
                kaynak = yanit.Kaynak,
                fallbackNedeni = yanit.FallbackNedeni,
                sorguYanit = yanit.SorguYanit,
                islemler = yanit.Islemler,
                onerilenHarcamalar = yanit.OnerilenHarcamalar,
                onerilenGorevler = yanit.OnerilenGorevler
            };
        }

        public async Task<object> AsistanIslemKaydetAsync(
            int kullaniciId,
            AsistanIslemDto request,
            CancellationToken cancellationToken = default)
        {
            var baslik = request.Baslik.Trim();
            var tur = (request.Tur ?? "Gorev").Trim();
            var tarih = DateTime.Today;
            if (!string.IsNullOrWhiteSpace(request.Tarih) &&
                DateTime.TryParseExact(request.Tarih.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
            {
                tarih = parsedDate.Date;
            }

            switch (tur)
            {
                case "Harcama":
                case "Gelir":
                    {
                        var tutar = request.Tutar ?? 0m;
                        if (tutar <= 0)
                            return new { success = false, message = "Tutar 0'dan büyük olmalıdır." };

                        var islemTuru = tur == "Gelir" ? "Gelir" : "Gider";
                        var katTuru = islemTuru == "Gelir" ? "Gelir" : "Harcama";

                        Kategori? kategori = null;
                        if (request.KategoriId.HasValue)
                        {
                            kategori = await _context.Kategoriler.FirstOrDefaultAsync(k =>
                                k.Id == request.KategoriId.Value && k.Tur == katTuru && k.Durum == 1 &&
                                (k.KullaniciId == null || k.KullaniciId == kullaniciId), cancellationToken);
                        }
                        if (kategori == null && !string.IsNullOrWhiteSpace(request.KategoriAdi))
                        {
                            kategori = await _context.Kategoriler.FirstOrDefaultAsync(k =>
                                k.KategoriAdi == request.KategoriAdi && k.Tur == katTuru && k.Durum == 1 &&
                                (k.KullaniciId == null || k.KullaniciId == kullaniciId), cancellationToken);
                        }
                        kategori ??= await _context.Kategoriler.FirstOrDefaultAsync(k =>
                            k.Tur == katTuru && k.Durum == 1 && (k.KullaniciId == null || k.KullaniciId == kullaniciId), cancellationToken);

                        var ikon = IkonEslestirmeHelper.EslestirVeyaVarsayilan(request.Ikon, baslik, kategori?.Ikon);

                        int? tekrarId = null;
                        if (request.TekrarEdenMi == true)
                        {
                            var periyot = request.Periyot is "Haftalik" or "Yillik" ? request.Periyot : "Aylik";
                            var kural = new TekrarEdenIslem
                            {
                                Baslik = baslik,
                                Tutar = tutar,
                                IslemTuru = islemTuru,
                                Periyot = periyot,
                                IslemGunu = Math.Clamp(tarih.Day, 1, 31),
                                SonIslenmeTarihi = TekrarEdenIslemService.IlkIslenmeTarihi(periyot, tarih.Day, tarih, buDonemIsle: true, DateTime.Today),
                                AktifMi = true,
                                Durum = 1,
                                KategoriId = kategori?.Id,
                                KullaniciId = kullaniciId
                            };
                            _context.TekrarEdenIslemler.Add(kural);
                            await _context.SaveChangesAsync(cancellationToken);
                            tekrarId = kural.Id;
                        }

                        var harcama = new Harcama
                        {
                            Baslik = baslik,
                            Tutar = tutar,
                            IslemTuru = islemTuru,
                            Ikon = ikon,
                            Tarih = tarih,
                            KategoriId = kategori?.Id,
                            TekrarEdenIslemId = tekrarId,
                            KullaniciId = kullaniciId,
                            Durum = 1
                        };
                        _context.Harcamalar.Add(harcama);
                        await _context.SaveChangesAsync(cancellationToken);

                        var netBakiye = await BuAyNetBakiyeHesaplaAsync(kullaniciId, cancellationToken);

                        return new
                        {
                            success = true,
                            tur,
                            id = harcama.Id,
                            baslik = harcama.Baslik,
                            tutar = harcama.Tutar,
                            islemTuru = harcama.IslemTuru,
                            ikon,
                            tarih = harcama.Tarih.ToString("dd MMM"),
                            kategoriAdi = kategori?.KategoriAdi ?? islemTuru,
                            netBakiye,
                            message = request.TekrarEdenMi == true
                                ? $"Tekrar eden {(islemTuru == "Gelir" ? "gelir" : "gider")} eklendi."
                                : $"{(islemTuru == "Gelir" ? "Gelir" : "Gider")} kaydedildi."
                        };
                    }

                case "Gorev":
                    {
                        var trCulture = new CultureInfo("tr-TR");
                        Kategori? kategori = null;
                        if (request.KategoriId.HasValue)
                        {
                            kategori = await _context.Kategoriler.FirstOrDefaultAsync(k =>
                                k.Id == request.KategoriId.Value && k.Tur == "Gorev" && k.Durum == 1 &&
                                (k.KullaniciId == null || k.KullaniciId == kullaniciId), cancellationToken);
                        }
                        kategori ??= await _context.Kategoriler.FirstOrDefaultAsync(k =>
                            k.Tur == "Gorev" && k.Durum == 1 && (k.KullaniciId == null || k.KullaniciId == kullaniciId), cancellationToken);

                        DateTime? sonTarih = tarih;
                        if (string.IsNullOrWhiteSpace(request.Tarih))
                        {
                            sonTarih = null;
                        }
                        else if (DateTime.TryParseExact(request.Tarih.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dtExact) ||
                                 DateTime.TryParse(request.Tarih.Trim(), trCulture, DateTimeStyles.None, out dtExact) ||
                                 DateTime.TryParse(request.Tarih.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out dtExact))
                        {
                            sonTarih = dtExact.Date;
                        }

                        DateTime? hatirlatmaZamani = null;
                        if (request.EmailHatirlatmaAktif)
                        {
                            if (!string.IsNullOrWhiteSpace(request.HatirlatmaZamani) &&
                                (DateTime.TryParseExact(request.HatirlatmaZamani.Trim(), "yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var hz) ||
                                 DateTime.TryParse(request.HatirlatmaZamani.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out hz) ||
                                 DateTime.TryParse(request.HatirlatmaZamani.Trim(), trCulture, DateTimeStyles.AssumeLocal, out hz)))
                            {
                                hatirlatmaZamani = hz;
                            }
                            else if (sonTarih.HasValue)
                            {
                                var saatParca = !string.IsNullOrWhiteSpace(request.Saat) &&
                                    TimeSpan.TryParse(request.Saat.Trim().Replace('.', ':'), out var ts)
                                    ? ts
                                    : new TimeSpan(9, 0, 0);
                                hatirlatmaZamani = sonTarih.Value.Date.Add(saatParca);
                            }
                        }

                        var oncelik = request.Oncelik is "Dusuk" or "Orta" or "Yuksek" ? request.Oncelik : "Orta";
                        var gorev = new Gorev
                        {
                            Baslik = baslik,
                            Aciklama = string.IsNullOrWhiteSpace(request.NotIcerigi) ? null : request.NotIcerigi.Trim(),
                            SonTarih = sonTarih,
                            HatirlatmaZamani = hatirlatmaZamani,
                            MailGonderildiMi = false,
                            Oncelik = oncelik,
                            TamamlandiMi = false,
                            Durum = 1,
                            KategoriId = kategori?.Id,
                            KullaniciId = kullaniciId
                        };
                        _context.Gorevler.Add(gorev);
                        await _context.SaveChangesAsync(cancellationToken);

                        var bekleyenSayisi = await _context.Gorevler.AsNoTracking()
                            .CountAsync(g => g.KullaniciId == kullaniciId && g.Durum == 1 && !g.TamamlandiMi, cancellationToken);

                        var kullaniciEmail = await _context.Kullanicilar.AsNoTracking()
                            .Where(k => k.Id == kullaniciId)
                            .Select(k => k.Email)
                            .FirstOrDefaultAsync(cancellationToken);

                        string? warning = null;
                        string mesaj;
                        if (hatirlatmaZamani.HasValue && string.IsNullOrWhiteSpace(kullaniciEmail))
                        {
                            warning = $"Görev kaydedildi ancak profilinizde e-posta adresi boş olduğu için ({hatirlatmaZamani.Value:dd.MM.yyyy HH:mm}) mail hatırlatması gönderilemeyecek.";
                            mesaj = warning;
                        }
                        else if (hatirlatmaZamani.HasValue)
                        {
                            mesaj = $"Görev ve hatırlatma ({hatirlatmaZamani.Value:dd.MM.yyyy HH:mm}) kaydedildi.";
                        }
                        else
                        {
                            mesaj = "Görev kaydedildi.";
                        }

                        return new
                        {
                            success = true,
                            tur = "Gorev",
                            id = gorev.Id,
                            baslik = gorev.Baslik,
                            oncelik = gorev.Oncelik,
                            sonTarih = gorev.SonTarih?.ToString("dd MMM", trCulture) ?? "",
                            hatirlatmaMetni = gorev.HatirlatmaZamani?.ToString("dd MMM HH:mm", trCulture) ?? "",
                            bekleyenSayisi,
                            warning,
                            message = mesaj
                        };
                    }

                case "Not":
                    {
                        Kategori? kategori = null;
                        if (request.KategoriId.HasValue)
                        {
                            kategori = await _context.Kategoriler.FirstOrDefaultAsync(k =>
                                k.Id == request.KategoriId.Value && k.Tur == "Not" && k.Durum == 1 &&
                                (k.KullaniciId == null || k.KullaniciId == kullaniciId), cancellationToken);
                        }
                        var notKaydi = new NotKaydi
                        {
                            Baslik = baslik,
                            Icerik = string.IsNullOrWhiteSpace(request.NotIcerigi) ? request.KisaAciklama : request.NotIcerigi.Trim(),
                            OlusturmaTarihi = DateTime.Now,
                            GuncellemeTarihi = DateTime.Now,
                            SabitlendiMi = false,
                            Durum = 1,
                            KategoriId = kategori?.Id,
                            KullaniciId = kullaniciId
                        };
                        _context.Notlar.Add(notKaydi);
                        await _context.SaveChangesAsync(cancellationToken);

                        return new { success = true, tur = "Not", id = notKaydi.Id, baslik = notKaydi.Baslik, message = "Not oluşturuldu." };
                    }

                case "Aliskanlik":
                    {
                        var aliskanlik = new Aliskanlik
                        {
                            Ad = baslik,
                            Ikon = string.IsNullOrWhiteSpace(request.Ikon) ? "✦" : request.Ikon.Trim(),
                            HedefGunSayisi = 21,
                            Durum = 1,
                            KullaniciId = kullaniciId
                        };
                        _context.Aliskanliklar.Add(aliskanlik);
                        await _context.SaveChangesAsync(cancellationToken);

                        return new { success = true, tur = "Aliskanlik", id = aliskanlik.Id, baslik = aliskanlik.Ad, message = "Alışkanlık eklendi." };
                    }

                default:
                    {
                        var kayit = new GelenKutusuKaydi
                        {
                            Icerik = string.IsNullOrWhiteSpace(request.NotIcerigi) ? baslik : $"{baslik} — {request.NotIcerigi.Trim()}",
                            OlusturmaTarihi = DateTime.Now,
                            IslendiMi = false,
                            Durum = 1,
                            KullaniciId = kullaniciId
                        };
                        _context.GelenKutusu.Add(kayit);
                        await _context.SaveChangesAsync(cancellationToken);

                        var inboxSayisi = await _context.GelenKutusu.AsNoTracking()
                            .CountAsync(g => g.KullaniciId == kullaniciId && g.Durum == 1 && !g.IslendiMi, cancellationToken);

                        return new { success = true, tur = "GelenKutusu", id = kayit.Id, baslik, inboxSayisi, message = "Gelen kutusuna eklendi." };
                    }
            }
        }

        public async Task<object> HizliHarcamaKaydetAsync(
            int kullaniciId,
            HizliHarcamaRequest request,
            CancellationToken cancellationToken = default)
        {
            var islemTuru = request.IslemTuru == "Gelir" ? "Gelir" : "Gider";
            var kategoriTuru = islemTuru == "Gelir" ? "Gelir" : "Harcama";

            Kategori? secilenKategori = null;
            if (!string.IsNullOrWhiteSpace(request.TahminiKategori))
            {
                secilenKategori = await _context.Kategoriler
                    .FirstOrDefaultAsync(k => k.Tur == kategoriTuru && k.Durum == 1 && (k.KullaniciId == null || k.KullaniciId == kullaniciId) && k.KategoriAdi == request.TahminiKategori, cancellationToken);
            }
            secilenKategori ??= await _context.Kategoriler
                .FirstOrDefaultAsync(k => k.Tur == kategoriTuru && k.Durum == 1 && (k.KullaniciId == null || k.KullaniciId == kullaniciId), cancellationToken);

            var harcama = new Harcama
            {
                Baslik = request.Baslik.Trim(),
                Tutar = request.Tutar,
                IslemTuru = islemTuru,
                Ikon = IkonEslestirmeHelper.EslestirVeyaVarsayilan(null, request.Baslik, secilenKategori?.Ikon),
                Tarih = request.Tarih ?? DateTime.Today,
                KategoriId = secilenKategori?.Id,
                KullaniciId = kullaniciId,
                Durum = 1
            };

            _context.Harcamalar.Add(harcama);
            await _context.SaveChangesAsync(cancellationToken);

            var netBakiye = await BuAyNetBakiyeHesaplaAsync(kullaniciId, cancellationToken);

            return new
            {
                success = true,
                id = harcama.Id,
                baslik = harcama.Baslik,
                tutar = harcama.Tutar,
                islemTuru = harcama.IslemTuru,
                ikon = harcama.Ikon,
                tarih = harcama.Tarih.ToString("dd MMM"),
                kategoriAdi = secilenKategori?.KategoriAdi ?? "Genel",
                netBakiye
            };
        }

        public async Task<object> HizliGorevKaydetAsync(
            int kullaniciId,
            HizliGorevRequest request,
            CancellationToken cancellationToken = default)
        {
            var varsayilanKategori = await _context.Kategoriler
                .FirstOrDefaultAsync(k => k.Tur == "Gorev" && k.Durum == 1 && (k.KullaniciId == null || k.KullaniciId == kullaniciId), cancellationToken);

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
            await _context.SaveChangesAsync(cancellationToken);

            var bekleyenSayisi = await _context.Gorevler
                .AsNoTracking()
                .CountAsync(g => g.KullaniciId == kullaniciId && g.Durum == 1 && !g.TamamlandiMi, cancellationToken);

            return new
            {
                success = true,
                id = gorev.Id,
                baslik = gorev.Baslik,
                oncelik = gorev.Oncelik,
                sonTarih = gorev.SonTarih?.ToString("dd MMM") ?? "",
                bekleyenSayisi
            };
        }

        public async Task<object> GunuKapatAsync(
            int kullaniciId,
            GunuKapatRequest request,
            CancellationToken cancellationToken = default)
        {
            var bugun = DateTime.Today;
            var yarin = bugun.AddDays(1);
            int ertelenenSayi = 0;

            if (request.YarinaAktar)
            {
                var tamamlanmayanlar = await _context.Gorevler
                    .Where(g => g.KullaniciId == kullaniciId && g.Durum == 1 && !g.TamamlandiMi && g.SonTarih != null && g.SonTarih.Value.Date <= bugun)
                    .ToListAsync(cancellationToken);

                foreach (var g in tamamlanmayanlar)
                {
                    g.SonTarih = yarin;
                    ertelenenSayi++;
                }
            }

            var mod = request.Mod is "Verimli" or "Sakin" or "Yorgun" or "Daginik" ? request.Mod : "Sakin";
            var mevcut = await _context.GunSonuOzetleri
                .FirstOrDefaultAsync(o => o.KullaniciId == kullaniciId && o.Tarih == bugun, cancellationToken);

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

            await _context.SaveChangesAsync(cancellationToken);

            var kapanisMesaji = ertelenenSayi > 0
                ? $"Günü kapattın. {ertelenenSayi} görev yarına aktarıldı — şimdi zihnini dinlendirebilirsin."
                : "Günü kapattın. Bugün elinden geleni yaptın — şimdi dinlenme zamanı.";

            return new { success = true, mesaj = kapanisMesaji, ertelenenSayi, mod };
        }

        public async Task<object> OnemliGunEkleAsync(
            int kullaniciId,
            OnemliGunRequest request,
            CancellationToken cancellationToken = default)
        {
            var gun = new OnemliGun
            {
                Baslik = request.Baslik.Trim(),
                HedefTarih = request.HedefTarih.Date,
                Aciklama = string.IsNullOrWhiteSpace(request.Aciklama) ? null : request.Aciklama.Trim(),
                SabitlendiMi = true,
                Durum = 1,
                KullaniciId = kullaniciId
            };

            _context.OnemliGunler.Add(gun);
            await _context.SaveChangesAsync(cancellationToken);

            var kalanGun = (gun.HedefTarih - DateTime.Today).Days;
            return new
            {
                success = true,
                id = gun.Id,
                baslik = gun.Baslik,
                kalanGun,
                tarih = gun.HedefTarih.ToString("dd MMM yyyy")
            };
        }

        public async Task<bool> OnemliGunSilAsync(int kullaniciId, int id, CancellationToken cancellationToken = default)
        {
            var gun = await _context.OnemliGunler
                .FirstOrDefaultAsync(o => o.Id == id && o.KullaniciId == kullaniciId && o.Durum == 1, cancellationToken);

            if (gun == null) return false;

            gun.Durum = 0;
            await _context.SaveChangesAsync(cancellationToken);
            return true;
        }

        private async Task<decimal> BuAyNetBakiyeHesaplaAsync(int kullaniciId, CancellationToken cancellationToken)
        {
            var simdi = DateTime.Now;
            var ayBasi = new DateTime(simdi.Year, simdi.Month, 1);
            var sonrakiAy = ayBasi.AddMonths(1);

            var buAy = await _context.Harcamalar.AsNoTracking()
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1 && h.Tarih >= ayBasi && h.Tarih < sonrakiAy)
                .Select(h => new { h.IslemTuru, h.Tutar })
                .ToListAsync(cancellationToken);

            return buAy.Where(x => x.IslemTuru == "Gelir").Sum(x => x.Tutar)
                 - buAy.Where(x => x.IslemTuru != "Gelir").Sum(x => x.Tutar);
        }
    }
}
