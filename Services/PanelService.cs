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

        public PanelService(MizanDbContext context, IAsistanService asistanService)
        {
            _context = context;
            _asistanService = asistanService;
        }

        public async Task<object> HizliAraAsync(int kullaniciId, string? q, CancellationToken cancellationToken = default)
        {
            var aranan = (q ?? string.Empty).Trim();

            var linkler = await _context.YerImleri
                .AsNoTracking()
                .Where(y => y.KullaniciId == kullaniciId && y.Durum == 1 && (aranan == "" || y.Baslik.Contains(aranan) || y.Url.Contains(aranan)))
                .OrderBy(y => y.Sira)
                .Take(8)
                .Select(y => new { id = y.Id, baslik = y.Baslik, url = y.Url, altBilgi = "" })
                .ToListAsync(cancellationToken);

            if (aranan.Length == 0)
            {
                return new { notlar = Array.Empty<object>(), gorevler = Array.Empty<object>(), harcamalar = Array.Empty<object>(), linkler };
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
                .Select(g => new { id = g.Id, baslik = g.Baslik, url = $"/Gorev/Duzenle/{g.Id}", altBilgi = g.TamamlandiMi ? "Bitti" : "Görev" })
                .ToListAsync(cancellationToken);

            var harcamalar = await _context.Harcamalar
                .AsNoTracking()
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1 && h.Baslik.Contains(aranan))
                .OrderByDescending(h => h.Tarih)
                .Take(5)
                .Select(h => new { id = h.Id, baslik = h.Baslik, url = $"/Harcama/Duzenle/{h.Id}", altBilgi = $"{h.Tutar:N2}" })
                .ToListAsync(cancellationToken);

            return new { notlar, gorevler, harcamalar, linkler };
        }

        public async Task<object> AsistanaSorAsync(int kullaniciId, string mesaj, CancellationToken cancellationToken = default)
        {
            var yanit = await _asistanService.MesajAnalizEtAsync(mesaj.Trim(), kullaniciId, cancellationToken);

            return new
            {
                success = true,
                niyetTipi = yanit.NiyetTipi,
                yanitMetni = yanit.YanitMetni,
                kaynak = yanit.Kaynak,
                fallbackNedeni = yanit.FallbackNedeni,
                sorguYanit = yanit.SorguYanit,
                islemler = yanit.Islemler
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

        public async Task<object> GunuKapatAsync(
            int kullaniciId,
            GunuKapatRequest request,
            CancellationToken cancellationToken = default)
        {
            var bugun = DateTime.Today;
            var ertelenenSayi = request.YarinaAktar ? await YarinaTasiAsync(kullaniciId, bugun.AddDays(1), cancellationToken) : 0;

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
                ? $"Gün kapandı, {ertelenenSayi} iş yarına taşındı."
                : "Gün kapandı.";

            return new { success = true, mesaj = kapanisMesaji, ertelenenSayi, mod };
        }

        public async Task<int> GecikenleriTasiAsync(int kullaniciId, CancellationToken cancellationToken = default)
        {
            var sayi = await YarinaTasiAsync(kullaniciId, DateTime.Today, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            return sayi;
        }

        /// <summary>Son tarihi verilen günden önce olan açık işleri yarına alır; kaydetmek çağırana kalır.</summary>
        private async Task<int> YarinaTasiAsync(int kullaniciId, DateTime once, CancellationToken cancellationToken)
        {
            var isler = await _context.Gorevler
                .Where(g => g.KullaniciId == kullaniciId && g.Durum == 1 && !g.TamamlandiMi && g.SonTarih < once)
                .ToListAsync(cancellationToken);

            isler.ForEach(g => g.SonTarih = DateTime.Today.AddDays(1));
            return isler.Count;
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
    }
}
