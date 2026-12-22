using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Mizan.Controllers;
using Mizan.Data;
using Mizan.Models;
using Mizan.Models.ViewModels;

namespace Mizan.Services
{
    /// <summary>
    /// Spotlight asistanının okuma/sorgulama (Read Intent) taleplerini strictly AktifKullaniciId filtresiyle
    /// EF Core LINQ üzerinden güvenli biçimde çalıştırır. Hiçbir veri uydurmaz ve ham SQL üretmez.
    /// </summary>
    public class AsistanSorguService : IAsistanSorguService
    {
        private readonly MizanDbContext _context;
        private static readonly CultureInfo TrCulture = new("tr-TR");

        public AsistanSorguService(MizanDbContext context)
        {
            _context = context;
        }

        public async Task<AsistanSorguYanitDto> SorgulaAsync(
            int kullaniciId,
            AsistanSorguParamDto param,
            CancellationToken cancellationToken = default)
        {
            var kullanici = await _context.Kullanicilar
                .AsNoTracking()
                .FirstOrDefaultAsync(k => k.Id == kullaniciId, cancellationToken);
            var pb = string.IsNullOrWhiteSpace(kullanici?.ParaBirimi) ? "₺" : kullanici!.ParaBirimi;

            var tip = (param.SorguTipi ?? "Bakiye").Trim();

            return tip switch
            {
                "HarcamaToplam" => await FinansToplamSorgulaAsync(kullaniciId, param, "Gider", pb, cancellationToken),
                "GelirToplam" => await FinansToplamSorgulaAsync(kullaniciId, param, "Gelir", pb, cancellationToken),
                "Bakiye" => await BakiyeSorgulaAsync(kullaniciId, param, pb, cancellationToken),
                "GorevListe" => await GorevListeSorgulaAsync(kullaniciId, param, cancellationToken),
                "NotAra" => await NotAraSorgulaAsync(kullaniciId, param, cancellationToken),
                "AliskanlikDurum" => await AliskanlikDurumSorgulaAsync(kullaniciId, cancellationToken),
                "RadarOzet" => await RadarOzetSorgulaAsync(kullaniciId, param, cancellationToken),
                _ => await BakiyeSorgulaAsync(kullaniciId, param, pb, cancellationToken)
            };
        }

        private async Task<AsistanSorguYanitDto> FinansToplamSorgulaAsync(
            int kullaniciId,
            AsistanSorguParamDto param,
            string islemTuru,
            string pb,
            CancellationToken cancellationToken)
        {
            var (baslangic, bitis, donemEtiket) = TarihAraligiCozumle(param, varsayilanAyBasi: true);
            var bitisExclusive = bitis.AddDays(1);
            var katTur = islemTuru == "Gelir" ? "Gelir" : "Harcama";

            Kategori? seciliKategori = null;
            if (param.KategoriId.HasValue)
            {
                seciliKategori = await _context.Kategoriler.AsNoTracking()
                    .FirstOrDefaultAsync(k => k.Id == param.KategoriId.Value && k.Tur == katTur && k.Durum == 1 &&
                        (k.KullaniciId == null || k.KullaniciId == kullaniciId), cancellationToken);
            }

            var anahtar = (param.AnahtarKelime ?? string.Empty).Trim();
            if (seciliKategori == null && !string.IsNullOrWhiteSpace(anahtar))
            {
                var kullaniciKats = await _context.Kategoriler.AsNoTracking()
                    .Where(k => k.Tur == katTur && k.Durum == 1 && (k.KullaniciId == null || k.KullaniciId == kullaniciId))
                    .ToListAsync(cancellationToken);

                seciliKategori = kullaniciKats.FirstOrDefault(k =>
                    k.KategoriAdi.Contains(anahtar, StringComparison.OrdinalIgnoreCase) ||
                    anahtar.Contains(k.KategoriAdi, StringComparison.OrdinalIgnoreCase));
            }

            var sorgu = _context.Harcamalar
                .AsNoTracking()
                .Include(h => h.Kategori)
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1 &&
                            h.Tarih >= baslangic && h.Tarih < bitisExclusive);

            sorgu = islemTuru == "Gelir"
                ? sorgu.Where(h => h.IslemTuru == "Gelir")
                : sorgu.Where(h => h.IslemTuru != "Gelir");

            if (seciliKategori != null)
            {
                sorgu = sorgu.Where(h => h.KategoriId == seciliKategori.Id);
            }
            else if (!string.IsNullOrWhiteSpace(anahtar))
            {
                sorgu = sorgu.Where(h =>
                    h.Baslik.Contains(anahtar) ||
                    (h.Kategori != null && h.Kategori.KategoriAdi.Contains(anahtar)));
            }

            var kayitlar = await sorgu
                .OrderByDescending(h => h.Tarih)
                .ThenByDescending(h => h.Id)
                .ToListAsync(cancellationToken);

            var toplam = kayitlar.Sum(x => x.Tutar);
            var toplamStr = $"{toplam.ToString("N2", TrCulture)} {pb}";
            var konu = seciliKategori != null
                ? $"{seciliKategori.Ikon ?? "🏷️"} {seciliKategori.KategoriAdi}"
                : (!string.IsNullOrWhiteSpace(anahtar) ? $"\"{anahtar}\"" : (islemTuru == "Gelir" ? "Toplam Gelir" : "Toplam Harcama"));

            var turKelime = islemTuru == "Gelir" ? "gelir" : "harcama";
            var ozet = kayitlar.Count > 0
                ? $"{donemEtiket} döneminde {konu} için {kayitlar.Count} işlemde toplam {toplamStr} {turKelime} kaydın var."
                : $"{donemEtiket} döneminde {konu} için {turKelime} kaydı bulunamadı.";

            return new AsistanSorguYanitDto
            {
                SorguTipi = islemTuru == "Gelir" ? "GelirToplam" : "HarcamaToplam",
                Baslik = $"{konu} · {donemEtiket}",
                OzetMetin = ozet,
                AnaDeger = toplamStr,
                ParaBirimi = pb,
                ParaDegeriMi = true,
                IlgiliSayfaUrl = seciliKategori != null
                    ? $"/Harcama/Index?kategoriId={seciliKategori.Id}&islemTuru={islemTuru}"
                    : $"/Harcama/Index?islemTuru={islemTuru}",
                IlgiliSayfaMetni = "Finans'ta Gör →",
                Metrikler = new List<SorguMetrikDto>
                {
                    new() { Etiket = "Toplam", Deger = toplamStr, ParaMi = true, RenkSinif = islemTuru == "Gelir" ? "emerald" : null },
                    new() { Etiket = "İşlem Adedi", Deger = $"{kayitlar.Count} kayıt", ParaMi = false }
                },
                Ogeler = kayitlar.Take(4).Select(h => new SorguOgeDto
                {
                    Baslik = $"{h.Ikon ?? h.Kategori?.Ikon ?? "🏷️"} {h.Baslik}",
                    AltBilgi = $"{h.Tarih.ToString("dd MMM", TrCulture)} · {h.Kategori?.KategoriAdi ?? islemTuru}",
                    Rozet = $"{(islemTuru == "Gelir" ? "+" : "-")}{h.Tutar.ToString("N0", TrCulture)} {pb}",
                    Url = $"/Harcama/Duzenle/{h.Id}"
                }).ToList()
            };
        }

        private async Task<AsistanSorguYanitDto> BakiyeSorgulaAsync(
            int kullaniciId,
            AsistanSorguParamDto param,
            string pb,
            CancellationToken cancellationToken)
        {
            var (baslangic, bitis, donemEtiket) = TarihAraligiCozumle(param, varsayilanAyBasi: true);
            var bitisExclusive = bitis.AddDays(1);

            var kayitlar = await _context.Harcamalar
                .AsNoTracking()
                .Where(h => h.KullaniciId == kullaniciId && h.Durum == 1 &&
                            h.Tarih >= baslangic && h.Tarih < bitisExclusive)
                .Select(h => new { h.IslemTuru, h.Tutar })
                .ToListAsync(cancellationToken);

            var gelir = kayitlar.Where(x => x.IslemTuru == "Gelir").Sum(x => x.Tutar);
            var gider = kayitlar.Where(x => x.IslemTuru != "Gelir").Sum(x => x.Tutar);
            var net = gelir - gider;

            var gelirStr = $"+{gelir.ToString("N2", TrCulture)} {pb}";
            var giderStr = $"-{gider.ToString("N2", TrCulture)} {pb}";
            var netStr = $"{(net >= 0 ? "+" : "")}{net.ToString("N2", TrCulture)} {pb}";

            return new AsistanSorguYanitDto
            {
                SorguTipi = "Bakiye",
                Baslik = $"Finans Özeti · {donemEtiket}",
                OzetMetin = $"{donemEtiket} döneminde gelirin {gelirStr}, giderin {giderStr} ve net bakiyen {netStr}.",
                AnaDeger = netStr,
                ParaBirimi = pb,
                ParaDegeriMi = true,
                IlgiliSayfaUrl = "/Harcama/Index",
                IlgiliSayfaMetni = "Finans Paneline Git →",
                Metrikler = new List<SorguMetrikDto>
                {
                    new() { Etiket = "Gelir", Deger = gelirStr, ParaMi = true, RenkSinif = "emerald" },
                    new() { Etiket = "Gider", Deger = giderStr, ParaMi = true, RenkSinif = "danger" },
                    new() { Etiket = "Net Bakiye", Deger = netStr, ParaMi = true, RenkSinif = net >= 0 ? "emerald" : "danger" }
                }
            };
        }

        private async Task<AsistanSorguYanitDto> GorevListeSorgulaAsync(
            int kullaniciId,
            AsistanSorguParamDto param,
            CancellationToken cancellationToken)
        {
            var sorgu = _context.Gorevler
                .AsNoTracking()
                .Include(g => g.Kategori)
                .Where(g => g.KullaniciId == kullaniciId && g.Durum == 1);

            string donemEtiket = "Bekleyen Görevler";
            bool tarihFiltresiVar = !string.IsNullOrWhiteSpace(param.TarihBaslangic) || !string.IsNullOrWhiteSpace(param.TarihBitis);

            if (tarihFiltresiVar)
            {
                var (baslangic, bitis, etiket) = TarihAraligiCozumle(param, varsayilanAyBasi: false);
                var bitisExclusive = bitis.AddDays(1);
                sorgu = sorgu.Where(g => g.SonTarih != null && g.SonTarih >= baslangic && g.SonTarih < bitisExclusive);
                donemEtiket = etiket;
            }
            else
            {
                sorgu = sorgu.Where(g => !g.TamamlandiMi);
            }

            if (param.KategoriId.HasValue)
            {
                sorgu = sorgu.Where(g => g.KategoriId == param.KategoriId.Value);
            }

            if (!string.IsNullOrWhiteSpace(param.AnahtarKelime))
            {
                var q = param.AnahtarKelime.Trim();
                sorgu = sorgu.Where(g => g.Baslik.Contains(q) || (g.Aciklama != null && g.Aciklama.Contains(q)));
            }

            var gorevler = await sorgu
                .OrderBy(g => g.TamamlandiMi)
                .ThenBy(g => g.SonTarih ?? DateTime.MaxValue)
                .ThenByDescending(g => g.Oncelik == "Yuksek")
                .Take(8)
                .ToListAsync(cancellationToken);

            var bekleyenSayisi = gorevler.Count(g => !g.TamamlandiMi);
            var ozet = gorevler.Count > 0
                ? $"{donemEtiket} kapsamında {gorevler.Count} görev bulundu ({bekleyenSayisi} aktif)."
                : $"{donemEtiket} için kayıtlı görevin bulunmuyor.";

            return new AsistanSorguYanitDto
            {
                SorguTipi = "GorevListe",
                Baslik = $"Görevler · {donemEtiket}",
                OzetMetin = ozet,
                AnaDeger = $"{gorevler.Count} görev",
                IlgiliSayfaUrl = "/Gorev/Index",
                IlgiliSayfaMetni = "Görevlere Git →",
                Ogeler = gorevler.Select(g =>
                {
                    var oncelikEtiket = g.Oncelik switch { "Yuksek" => "Yüksek", "Dusuk" => "Düşük", _ => "Orta" };
                    var altParcalar = new List<string>();
                    if (g.SonTarih.HasValue) altParcalar.Add(g.SonTarih.Value.ToString("dd MMM", TrCulture));
                    if (g.HatirlatmaZamani.HasValue) altParcalar.Add($"🔔 {g.HatirlatmaZamani.Value:HH:mm}");
                    if (g.TamamlandiMi) altParcalar.Add("Tamamlandı");

                    return new SorguOgeDto
                    {
                        Baslik = g.Baslik,
                        AltBilgi = string.Join(" · ", altParcalar),
                        Rozet = oncelikEtiket,
                        Url = $"/Gorev/Duzenle/{g.Id}"
                    };
                }).ToList()
            };
        }

        private async Task<AsistanSorguYanitDto> NotAraSorgulaAsync(
            int kullaniciId,
            AsistanSorguParamDto param,
            CancellationToken cancellationToken)
        {
            var sorgu = _context.Notlar
                .AsNoTracking()
                .Include(n => n.Kategori)
                .Where(n => n.KullaniciId == kullaniciId && n.Durum == 1);

            if (param.KategoriId.HasValue)
                sorgu = sorgu.Where(n => n.KategoriId == param.KategoriId.Value);

            var q = (param.AnahtarKelime ?? string.Empty).Trim();
            if (!string.IsNullOrWhiteSpace(q))
            {
                sorgu = sorgu.Where(n => n.Baslik.Contains(q) || (n.Icerik != null && n.Icerik.Contains(q)));
            }

            var notlar = await sorgu
                .OrderByDescending(n => n.SabitlendiMi)
                .ThenByDescending(n => n.GuncellemeTarihi)
                .Take(6)
                .ToListAsync(cancellationToken);

            var baslik = string.IsNullOrWhiteSpace(q) ? "Son Notların" : $"Not Araması · \"{q}\"";
            var ozet = notlar.Count > 0
                ? $"Notlarında eşleşen {notlar.Count} kayıt bulundu."
                : $"Aramana uygun not bulunamadı.";

            return new AsistanSorguYanitDto
            {
                SorguTipi = "NotAra",
                Baslik = baslik,
                OzetMetin = ozet,
                AnaDeger = $"{notlar.Count} not",
                IlgiliSayfaUrl = string.IsNullOrWhiteSpace(q) ? "/Not/Index" : $"/Not/Index?arama={Uri.EscapeDataString(q)}",
                IlgiliSayfaMetni = "Notlara Git →",
                Ogeler = notlar.Select(n => new SorguOgeDto
                {
                    Baslik = n.Baslik,
                    AltBilgi = $"{n.Kategori?.KategoriAdi ?? "Genel"} · {n.GuncellemeTarihi.ToString("dd MMM HH:mm", TrCulture)}",
                    Rozet = n.SabitlendiMi ? "Sabit" : "Not",
                    Url = $"/Not/Duzenle/{n.Id}"
                }).ToList()
            };
        }

        private async Task<AsistanSorguYanitDto> AliskanlikDurumSorgulaAsync(
            int kullaniciId,
            CancellationToken cancellationToken)
        {
            var bugun = DateTime.Today;
            var liste = await _context.Aliskanliklar
                .AsNoTracking()
                .Include(a => a.Kayitlar)
                .Where(a => a.KullaniciId == kullaniciId && a.Durum == 1)
                .OrderBy(a => a.Id)
                .ToListAsync(cancellationToken);

            var detaylar = liste.Select(a =>
            {
                var gunler = a.Kayitlar.Where(k => k.TamamlandiMi).Select(k => k.Tarih.Date).ToHashSet();
                return new
                {
                    a.Ad,
                    Ikon = string.IsNullOrWhiteSpace(a.Ikon) ? "✦" : a.Ikon,
                    BugunTamam = gunler.Contains(bugun),
                    Seri = AliskanlikController.SeriHesapla(gunler, bugun)
                };
            }).ToList();

            var tamam = detaylar.Count(x => x.BugunTamam);
            var enUzun = detaylar.Any() ? detaylar.Max(x => x.Seri) : 0;

            return new AsistanSorguYanitDto
            {
                SorguTipi = "AliskanlikDurum",
                Baslik = "Bugünkü Alışkanlık Durumun",
                OzetMetin = detaylar.Count > 0
                    ? $"Bugün {detaylar.Count} alışkanlıktan {tamam} tanesini tamamladın. En yüksek aktif serin: {enUzun} gün."
                    : "Henüz aktif bir alışkanlık tanımlamadın.",
                AnaDeger = $"{tamam}/{detaylar.Count}",
                IlgiliSayfaUrl = "/Aliskanlik/Index",
                IlgiliSayfaMetni = "Alışkanlıklara Git →",
                Ogeler = detaylar.Take(6).Select(x => new SorguOgeDto
                {
                    Baslik = $"{x.Ikon} {x.Ad}",
                    AltBilgi = x.Seri > 0 ? $"{x.Seri} gün seri" : "Seri başlangıcı",
                    Rozet = x.BugunTamam ? "✓ Tamam" : "Bekliyor",
                    Url = "/Aliskanlik/Index"
                }).ToList()
            };
        }

        private async Task<AsistanSorguYanitDto> RadarOzetSorgulaAsync(
            int kullaniciId,
            AsistanSorguParamDto param,
            CancellationToken cancellationToken)
        {
            var varsayilanBaslangic = DateTime.Today.AddDays(-6);
            var baslangic = ParseTarih(param.TarihBaslangic) ?? varsayilanBaslangic;
            var bitis = ParseTarih(param.TarihBitis) ?? DateTime.Today;
            var bitisExclusive = bitis.AddDays(1);

            var sorgu = _context.RadarOgeleri
                .AsNoTracking()
                .Where(r => r.KullaniciId == kullaniciId && r.EklenmeTarihi >= baslangic && r.EklenmeTarihi < bitisExclusive);

            var q = (param.AnahtarKelime ?? string.Empty).Trim();
            if (!string.IsNullOrWhiteSpace(q))
            {
                sorgu = sorgu.Where(r =>
                    r.Baslik.Contains(q) ||
                    (r.Ozet != null && r.Ozet.Contains(q)) ||
                    (r.NedenOnemli != null && r.NedenOnemli.Contains(q)));
            }

            var ogeler = await sorgu
                .OrderByDescending(r => r.OnemPuani)
                .ThenByDescending(r => r.YayinTarihi)
                .Take(5)
                .ToListAsync(cancellationToken);

            var ozet = ogeler.Count > 0
                ? $"Seçili aralıkta en yüksek puanlı {ogeler.Count} Radar başlığı listelendi."
                : "Bu aralıkta henüz Radar öğesi yok. Radar sayfasından anlık tarama başlatabilirsin.";

            return new AsistanSorguYanitDto
            {
                SorguTipi = "RadarOzet",
                Baslik = "📡 Öne Çıkan Radar Haberleri",
                OzetMetin = ozet,
                AnaDeger = ogeler.Count > 0 ? $"En yüksek {ogeler[0].OnemPuani}/10" : "0 öğe",
                IlgiliSayfaUrl = "/Radar/Index",
                IlgiliSayfaMetni = "Mizan Radar'a Git →",
                Ogeler = ogeler.Select(r => new SorguOgeDto
                {
                    Baslik = r.Baslik,
                    AltBilgi = $"{r.Kaynak ?? "Radar"} · {r.YayinTarihi.ToString("dd MMM", TrCulture)}",
                    Rozet = $"{r.OnemPuani}/10",
                    Url = r.Link,
                    HariciUrl = true
                }).ToList()
            };
        }

        private static (DateTime Baslangic, DateTime Bitis, string Etiket) TarihAraligiCozumle(
            AsistanSorguParamDto param,
            bool varsayilanAyBasi)
        {
            var bugun = DateTime.Today;
            var bas = ParseTarih(param.TarihBaslangic);
            var bit = ParseTarih(param.TarihBitis);

            if (bas.HasValue && bit.HasValue)
            {
                if (bas.Value == bit.Value)
                {
                    var gunEtiket = bas.Value == bugun ? "Bugün"
                        : bas.Value == bugun.AddDays(1) ? "Yarın"
                        : bas.Value == bugun.AddDays(-1) ? "Dün"
                        : bas.Value.ToString("d MMMM yyyy", TrCulture);
                    return (bas.Value, bit.Value, gunEtiket);
                }
                return (bas.Value, bit.Value, $"{bas.Value:dd MMM} – {bit.Value:dd MMM}");
            }

            if (bas.HasValue)
            {
                var bitVal = bas.Value > bugun ? bas.Value : bugun;
                var etiket = bas.Value == bitVal
                    ? (bas.Value == bugun ? "Bugün" : bas.Value == bugun.AddDays(1) ? "Yarın" : bas.Value.ToString("d MMMM", TrCulture))
                    : $"{bas.Value:dd MMM} – {bitVal:dd MMM}";
                return (bas.Value, bitVal, etiket);
            }

            if (varsayilanAyBasi)
            {
                var ayBasi = new DateTime(bugun.Year, bugun.Month, 1);
                var aySonu = ayBasi.AddMonths(1).AddDays(-1);
                return (ayBasi, aySonu, "Bu Ay");
            }

            return (bugun, bugun, "Bugün");
        }

        private static DateTime? ParseTarih(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            if (DateTime.TryParseExact(raw.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                return dt.Date;
            if (DateTime.TryParse(raw.Trim(), TrCulture, DateTimeStyles.None, out dt))
                return dt.Date;
            return null;
        }
    }
}
