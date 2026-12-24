using System.Globalization;
using System.Text.RegularExpressions;
using Mizan.Models.ViewModels;

namespace Mizan.Services
{
    /// <summary>
    /// Harici API erişilemediğinde veya API anahtarı boşken devreye giren yerel yedek asistan servisi.
    /// Regex ve Türkçe kalıplarla harcama, gelir, tekrar eden işlem, görev (tarih + saat + hatırlatma) ve odak yanıtları üretir.
    /// </summary>
    public class YerelAsistanService : IAsistanService
    {
        private readonly IAsistanSorguService _sorguService;
        private static readonly CultureInfo TrCulture = new("tr-TR");

        public YerelAsistanService(IAsistanSorguService sorguService)
        {
            _sorguService = sorguService;
        }

        // "1.500", "12.000,50", "165,5" ve "12 bin"; sayının ortasından eşleşmez
        private const string TutarDeseni =
            @"(?<![\d.,])(?<tutar>\d{1,3}(?:[.,]\d{3})+(?:[.,]\d{1,2})?|\d+(?:[.,]\d{1,2})?)(?<bin>\s*bin(?!\p{L}))?";

        private static readonly Regex HarcamaRegex = new(
            TutarDeseni + @"\s*(?:₺|(?:tl|türk\s*lirası)(?!\p{L})|lira\p{L}*)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex TekrarAyinGunuRegex = new(
            @"her\s+ay(?:ın|in)?\s*(?<gun>\d{1,2})['’]?[iıuü]?",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex SayiRegex = new(
            @"(?=\d{2}|\d[.,]\d|\d\s*bin)" + TutarDeseni + @"(?![\p{L}\d]|[.,]\d)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // Gün adından sonra gelebilen ekler: "cumaya", "salı günü", "pazar'a kadar"
        private const string GunEki =
            @"(?:['’]?(?:ya|ye|yı|yi|dan|den|nın|nin|ki|a|e|ı|i|ın|in))?(?:\s+günü)?(?:\s+kadar)?(?!\p{L})";

        private static readonly (Regex Desen, DayOfWeek Gun)[] GunDesenleri = new (string Ad, DayOfWeek Gun)[]
        {
            ("pazartesi", DayOfWeek.Monday),
            ("sal[ıi]", DayOfWeek.Tuesday),
            ("[çc]ar[şs]amba", DayOfWeek.Wednesday),
            ("per[şs]embe", DayOfWeek.Thursday),
            ("cuma", DayOfWeek.Friday),
            ("cumartesi", DayOfWeek.Saturday),
            ("pazar", DayOfWeek.Sunday)
        }.Select(g => (new Regex(@"(?<!\p{L})" + g.Ad + GunEki, RegexOptions.Compiled), g.Gun)).ToArray();

        private static readonly Regex DunRegex = new(@"(?<!\p{L})dün(?:kü)?(?!\p{L})", RegexOptions.Compiled);

        /// <summary>Anahtarı sözcük başında arar: "dün" "dünya"yı, "burs" "Bursa"yı yakalamaz, "bursum" yakalanır.</summary>
        private static bool SozcukVar(string kucukMetin, string anahtar) =>
            Regex.IsMatch(kucukMetin, @"(?<!\p{L})" + Regex.Escape(anahtar) + (anahtar == "burs" ? "(?!a)" : ""));

        private static decimal? TutarOku(Match eslesme)
        {
            var ham = eslesme.Groups["tutar"].Value;
            var son = ham.LastIndexOfAny(['.', ',']);
            // Son ayraçtan sonra üç hane varsa binlik ayraçtır, kuruş değildir
            var kurusVar = son >= 0 && ham.Length - son - 1 <= 2;
            var tam = (kurusVar ? ham[..son] : ham).Replace(".", "").Replace(",", "");
            var metin = kurusVar ? tam + "." + ham[(son + 1)..] : tam;

            if (!decimal.TryParse(metin, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var tutar)) return null;
            return eslesme.Groups["bin"].Success ? tutar * 1000m : tutar;
        }

        // Saat yakalama: "14:00", "saat 14.30", "sabah 9'da", "akşam 8'de", "saat 15'te"
        private static readonly Regex SaatKolonRegex = new(
            @"(?:saat\s*)?(?<saat>[01]?\d|2[0-3])[:.](?<dakika>[0-5]\d)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex SaatEkRegex = new(
            @"(?<donem>sabah|öğle|ogle|akşam|aksam|gece)?\s*(?:saat\s*)?(?<saat>[01]?\d|2[0-3])\s*['’]?\s*(?:da|de|ta|te|a|e)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly string[] GorevAnahtarKelimeleri =
        {
            "yarın", "yarin", "öbür gün", "obur gun", "akşam", "bugün", "lazım",
            "bitir", "unutma", "teslim", "hazırla", "yap", "gönder", "ara", "oku",
            "çalış", "kontrol", "planla", "toplantı", "ödev", "sunum", "sınav",
            "mail", "rapor", "güncelle", "düzenle", "tamamla", "al", "öde",
            "ekle", "prova", "görev koy", "gorev koy", "görev ekle", "hatırlat", "hatirlat", "git"
        };

        private static readonly string[] OdakStresKelimeleri =
        {
            "dikkatim dağılıyor", "dikkatim dagiliyor", "odaklanamıyorum", "odaklanamiyorum",
            "odak", "çok iş var", "cok is var", "yorgun", "stres", "bunaldım", "bunaldim",
            "yetişmeyecek", "yetismeyecek", "başlayamıyorum", "baslayamiyorum",
            "erteliyorum", "sıkıldım", "sikildim", "dağınık", "daginik", "kaygı"
        };

        private static readonly string[] GorevYuksekOncelik =
        {
            "acil", "hemen", "teslim", "sınav", "sunum", "mutlaka", "önemli", "kritik", "banka"
        };

        private static readonly string[] GorevDusukOncelik =
        {
            "sonra", "müsait", "boş", "acelesi yok", "hafta sonu"
        };

        private static readonly string[] GelirAnahtarKelimeleri =
        {
            "burs", "maaş", "maas", "freelance", "harçlık", "harclik",
            "yattı", "yatti", "gelir", "kazandım", "kazandim", "ödeme aldım",
            "odeme aldim", "tahsilat", "satış", "satis", "prim", "avans"
        };

        private static readonly HashSet<string> HarcamaDolguKelimeler = new(StringComparer.OrdinalIgnoreCase)
        {
            "bugün", "dün", "için", "ve", "bir", "tane", "verdim", "harcadım",
            "ödedim", "aldım", "tuttum", "tuttu", "gitti", "kadar", "da", "de",
            "ile", "yattı", "yatti", "kişi", "başı", "düştü", "her", "ayın", "ayin"
        };

        public async Task<AsistanYanitDto> MesajAnalizEtAsync(string mesaj, int? kullaniciId = null, CancellationToken cancellationToken = default)
        {
            var yanit = new AsistanYanitDto { Kaynak = "Yerel" };

            if (string.IsNullOrWhiteSpace(mesaj))
            {
                yanit.YanitMetni = "Dinliyorum. Bir harcama, gelir, görev ekleyebilir ya da verilerinle ilgili soru sorabilirsin.";
                return yanit;
            }

            var temizMesaj = mesaj.Trim();
            var kucukMesaj = temizMesaj.ToLower(TrCulture);

            // ÖNCE Okuma / Sorgu (Read Intent) kontrolü
            var sorguParam = SorguNiyetiCozumle(temizMesaj, kucukMesaj);
            if (sorguParam != null && kullaniciId.HasValue)
            {
                var sorguYanit = await _sorguService.SorgulaAsync(kullaniciId.Value, sorguParam, cancellationToken);
                yanit.NiyetTipi = "Sorgu";
                yanit.SorguParam = sorguParam;
                yanit.SorguYanit = sorguYanit;
                yanit.YanitMetni = sorguYanit.OzetMetin;
                return yanit;
            }

            var parcalar = Regex.Split(temizMesaj, @"(?:(?:,(?!\d)|(?<!\d),|[;\n])+|\s+ve\s+|\s+bir\s+de\s+|\s+ayrıca\s+)", RegexOptions.IgnoreCase)
                .Select(p => p.Trim())
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .ToList();

            foreach (var parca in parcalar)
            {
                var parcaKucuk = parca.ToLower(TrCulture);
                var tekrarMatch = TekrarAyinGunuRegex.Match(parca);
                bool tekrarEden = tekrarMatch.Success || parcaKucuk.Contains("her ay") || parcaKucuk.Contains("her hafta") || parcaKucuk.Contains("her yıl");
                string? periyot = parcaKucuk.Contains("her hafta") ? "Haftalik"
                    : parcaKucuk.Contains("her yıl") || parcaKucuk.Contains("her yil") ? "Yillik"
                    : tekrarEden ? "Aylik" : null;

                var harcamaEslesmeleri = HarcamaRegex.Matches(parca);
                bool gelirMi = GelirAnahtarKelimeleri.Any(k => SozcukVar(parcaKucuk, k));
                bool finansKelimesiVar = gelirMi
                    || parcaKucuk.Contains("kira") || parcaKucuk.Contains("kahve") || parcaKucuk.Contains("düştü") || parcaKucuk.Contains("fatura");

                if (harcamaEslesmeleri.Count > 0 || (finansKelimesiVar && SayiRegex.IsMatch(parca)))
                {
                    Match? match = harcamaEslesmeleri.Count > 0
                        ? harcamaEslesmeleri[0]
                        : SayiRegex.Matches(parca).Cast<Match>().LastOrDefault(m =>
                            !tekrarMatch.Success || m.Index != tekrarMatch.Groups["gun"].Index);

                    if (match != null)
                    {
                        if (TutarOku(match) is { } tutar && tutar > 0)
                        {
                            var oncekiMetin = parca[..match.Index].Trim();
                            var sonrakiMetin = parca[(match.Index + match.Length)..].Trim();

                            var islemTuru = gelirMi ? "Gelir" : "Gider";
                            var baslik = HarcamaBasligiCikar(oncekiMetin, sonrakiMetin, islemTuru);
                            var kategori = islemTuru == "Gelir"
                                ? GelirKategorisiTahminEt(baslik + " " + parca)
                                : HarcamaKategorisiTahminEt(baslik + " " + parca);

                            var tarih = DunRegex.IsMatch(parcaKucuk)
                                ? DateTime.Today.AddDays(-1)
                                : DateTime.Today;

                            if (tekrarMatch.Success && int.TryParse(tekrarMatch.Groups["gun"].Value, out int gun))
                            {
                                var gecerliGun = Math.Min(Math.Clamp(gun, 1, 31), DateTime.DaysInMonth(DateTime.Today.Year, DateTime.Today.Month));
                                tarih = new DateTime(DateTime.Today.Year, DateTime.Today.Month, gecerliGun);
                            }

                            var ikon = IkonEslestirmeHelper.EslestirVeyaVarsayilan(null, baslik + " " + parca);

                            yanit.OnerilenHarcamalar.Add(new OnerilenHarcamaDto
                            {
                                Baslik = baslik,
                                Tutar = tutar,
                                IslemTuru = islemTuru,
                                TahminiKategori = kategori,
                                Tarih = tarih
                            });

                            yanit.Islemler.Add(new AsistanIslemDto
                            {
                                Tur = islemTuru == "Gelir" ? "Gelir" : "Harcama",
                                Baslik = baslik,
                                Tutar = tutar,
                                KategoriAdi = kategori,
                                Ikon = ikon,
                                Tarih = tarih.ToString("yyyy-MM-dd"),
                                EmailHatirlatmaAktif = false,
                                TekrarEdenMi = tekrarEden,
                                Periyot = periyot,
                                KisaAciklama = tekrarEden
                                    ? $"{periyot} tekrar eden {(islemTuru == "Gelir" ? "gelir" : "gider")} önerisi"
                                    : $"{kategori} · {tarih:dd MMM}"
                            });

                            continue;
                        }
                    }
                }

                // Harcama içermeyen parçada görev kontrolü
                bool odakCumlesiMi = OdakStresKelimeleri.Any(k => parcaKucuk.Contains(k));
                if (!odakCumlesiMi && GorevAnahtarKelimeleri.Any(k => SozcukVar(parcaKucuk, k)))
                {
                    var gorevBaslik = GorevBasligiTemizle(parca);
                    if (!string.IsNullOrWhiteSpace(gorevBaslik) && gorevBaslik.Length >= 3)
                    {
                        var sonTarih = GorevTarihiTahminEt(parcaKucuk);
                        var saat = GorevSaatiTahminEt(parcaKucuk) ?? "09:00";
                        var hatirlatma = $"{sonTarih:yyyy-MM-dd}T{saat}";
                        var oncelik = GorevOnceligiTahminEt(parcaKucuk);

                        yanit.OnerilenGorevler.Add(new OnerilenGorevDto
                        {
                            Baslik = gorevBaslik,
                            TahminiSonTarih = sonTarih,
                            Oncelik = oncelik
                        });

                        yanit.Islemler.Add(new AsistanIslemDto
                        {
                            Tur = "Gorev",
                            Baslik = gorevBaslik,
                            Tarih = sonTarih.ToString("yyyy-MM-dd"),
                            Saat = saat,
                            HatirlatmaZamani = hatirlatma,
                            EmailHatirlatmaAktif = true,
                            Oncelik = oncelik,
                            Ikon = "✅",
                            KisaAciklama = $"Son tarih: {sonTarih:dd MMM} · Hatırlatma: {saat}"
                        });
                    }
                }
            }

            bool odakDestegiGerekli = OdakStresKelimeleri.Any(k => kucukMesaj.Contains(k));
            bool kayitVar = yanit.Islemler.Any();

            if (odakDestegiGerekli)
            {
                var odakMesaji = OdakYanitiSec(kucukMesaj);
                yanit.YanitMetni = kayitVar
                    ? $"{odakMesaji} Ayrıca bahsettiğin kayıtları aşağıda hazırladım, istersen tek tıkla ekleyebilirsin."
                    : odakMesaji;
            }
            else if (kayitVar)
            {
                yanit.YanitMetni = "Kayıtlarını tarih ve hatırlatma saatiyle birlikte hazırladım; düzenleyip onaylayabilirsin.";
            }
            else if (SelamlamaMi(kucukMesaj))
            {
                yanit.YanitMetni = "Merhaba, zihnini sadeleştirmeye hazırım. Örneğin \"Yarın Ziraat Bankası'na git diye görev koy\" veya \"Kahve 165 TL\" yazabilirsin.";
            }
            else
            {
                yanit.YanitMetni = "Notunu aldım. Harcama/gelir için tutar, görev için eylem/tarih yazabilir ya da 'bu ay ne kadar harcadım?' gibi sorular sorabilirsin.";
            }

            return yanit;
        }

        private static AsistanSorguParamDto? SorguNiyetiCozumle(string orijinal, string kucuk)
        {
            // Yeni tutar girişi varsa ("150 TL", "200 lira") kayıt ekleme niyetidir
            if (HarcamaRegex.IsMatch(orijinal)) return null;

            bool soruIsareti = orijinal.Contains('?');
            bool sorguKalibi =
                soruIsareti ||
                kucuk.Contains("ne kadar") ||
                kucuk.Contains("kaç ") || kucuk.Contains("kac ") ||
                kucuk.Contains("neler") || kucuk.Contains("ne var") ||
                kucuk.Contains("nedir") || kucuk.Contains(" ne") && (kucuk.EndsWith(" ne") || kucuk.Contains(" ne?")) ||
                kucuk.Contains("göster") || kucuk.Contains("goster") ||
                kucuk.Contains("listele") || kucuk.Contains("özeti") || kucuk.Contains("ozeti") ||
                kucuk.Contains("durumum") || kucuk.Contains("bakiyem") ||
                kucuk.Contains("harcadım") || kucuk.Contains("harcadim") ||
                kucuk.Contains("görevlerim") || kucuk.Contains("gorevlerim") ||
                kucuk.Contains("notlarımda") || kucuk.Contains("notlarimda") ||
                kucuk.Contains("haberleri") || kucuk.Contains("haberler");

            // Açıkça ekleme komutuysa sorgu sayma
            if (kucuk.Contains("ekle") || kucuk.Contains("görev koy") || kucuk.Contains("gorev koy") || kucuk.Contains("hatırlat") || kucuk.Contains("kaydet"))
                return null;

            if (!sorguKalibi) return null;

            var bugun = DateTime.Today;
            DateTime? bas = null;
            DateTime? bit = null;

            if (kucuk.Contains("yarın") || kucuk.Contains("yarin"))
            {
                bas = bugun.AddDays(1);
                bit = bugun.AddDays(1);
            }
            else if (kucuk.Contains("bugün") || kucuk.Contains("bugun"))
            {
                bas = bugun;
                bit = bugun;
            }
            else if (DunRegex.IsMatch(kucuk) || Regex.IsMatch(kucuk, @"\bdun\b"))
            {
                bas = bugun.AddDays(-1);
                bit = bugun.AddDays(-1);
            }
            else if (kucuk.Contains("son 7 gün") || kucuk.Contains("son 7 gun") || kucuk.Contains("bu hafta"))
            {
                bas = bugun.AddDays(-6);
                bit = bugun;
            }
            else if (kucuk.Contains("geçen ay") || kucuk.Contains("gecen ay"))
            {
                var gecenAy = new DateTime(bugun.Year, bugun.Month, 1).AddMonths(-1);
                bas = gecenAy;
                bit = gecenAy.AddMonths(1).AddDays(-1);
            }
            else if (kucuk.Contains("bu ay"))
            {
                var ayBasi = new DateTime(bugun.Year, bugun.Month, 1);
                bas = ayBasi;
                bit = ayBasi.AddMonths(1).AddDays(-1);
            }

            string tip;
            string? anahtar = null;

            if (kucuk.Contains("radar") || kucuk.Contains("haber") || kucuk.Contains("fırsat") || kucuk.Contains("firsat") || kucuk.Contains("sertifika"))
            {
                tip = "RadarOzet";
            }
            else if (kucuk.Contains("alışkanlık") || kucuk.Contains("aliskanlik") || kucuk.Contains("seri") || kucuk.Contains("streak"))
            {
                tip = "AliskanlikDurum";
            }
            else if (kucuk.Contains("notlar") || kucuk.Contains("notum") || kucuk.Contains("not ara"))
            {
                tip = "NotAra";
                anahtar = AnahtarKelimeTemizle(orijinal, new[] { "notlarımda", "notlarimda", "notlarda", "notlarım", "notlarim", "not", "ara", "var mı", "var mi", "neler", "ne", "bul" });
            }
            else if (kucuk.Contains("görev") || kucuk.Contains("gorev") || kucuk.Contains("yapılacak") || kucuk.Contains("yapilacak") || kucuk.Contains("ödev") || kucuk.Contains("teslim"))
            {
                tip = "GorevListe";
            }
            else if (kucuk.Contains("bakiye") || kucuk.Contains("net ") || (kucuk.Contains("gelir") && (kucuk.Contains("gider") || kucuk.Contains("bakiye"))))
            {
                tip = "Bakiye";
            }
            else if (kucuk.Contains("gelir") || kucuk.Contains("kazand") || SozcukVar(kucuk, "burs") || kucuk.Contains("maaş") || kucuk.Contains("maas"))
            {
                tip = "GelirToplam";
                if (SozcukVar(kucuk, "burs")) anahtar = "Burs";
                else if (kucuk.Contains("maaş") || kucuk.Contains("maas")) anahtar = "Maaş";
                else if (kucuk.Contains("freelance")) anahtar = "Freelance";
            }
            else if (kucuk.Contains("harca") || kucuk.Contains("gider") || kucuk.Contains("ne kadar"))
            {
                tip = "HarcamaToplam";
                if (kucuk.Contains("yeme") || kucuk.Contains("yemek") || kucuk.Contains("içme") || kucuk.Contains("icme") || kucuk.Contains("kahve"))
                    anahtar = kucuk.Contains("kahve") ? "kahve" : "Yeme-İçme";
                else if (kucuk.Contains("ulaşım") || kucuk.Contains("ulasim") || kucuk.Contains("metro") || kucuk.Contains("otobüs"))
                    anahtar = "Ulaşım";
                else if (kucuk.Contains("eğitim") || kucuk.Contains("egitim") || kucuk.Contains("kitap"))
                    anahtar = "Eğitim";
                else if (kucuk.Contains("market"))
                    anahtar = "market";
                else if (kucuk.Contains("kira"))
                    anahtar = "kira";
            }
            else
            {
                return null;
            }

            return new AsistanSorguParamDto
            {
                SorguTipi = tip,
                TarihBaslangic = bas?.ToString("yyyy-MM-dd"),
                TarihBitis = bit?.ToString("yyyy-MM-dd"),
                AnahtarKelime = string.IsNullOrWhiteSpace(anahtar) ? null : anahtar
            };
        }

        private static string? AnahtarKelimeTemizle(string orijinal, string[] durakKelimeler)
        {
            var temiz = orijinal.Replace("?", "").Replace("\"", "").Trim();
            foreach (var d in durakKelimeler)
            {
                temiz = Regex.Replace(temiz, $@"\b{Regex.Escape(d)}\b", " ", RegexOptions.IgnoreCase);
            }
            temiz = Regex.Replace(temiz, @"\s+", " ").Trim();
            return temiz.Length >= 2 ? temiz : null;
        }

        private static string HarcamaBasligiCikar(string onceki, string sonraki, string islemTuru)
        {
            var kaynak = !string.IsNullOrWhiteSpace(onceki) ? onceki : sonraki;
            if (string.IsNullOrWhiteSpace(kaynak))
                return islemTuru == "Gelir" ? "Genel Gelir" : "Genel Harcama";

            var temizKaynak = TekrarAyinGunuRegex.Replace(kaynak, " ");
            var kelimeler = temizKaynak
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(k => k.Trim('.', ',', ':', ';', '-', '\'', '"'))
                .Where(k => !string.IsNullOrWhiteSpace(k) && !HarcamaDolguKelimeler.Contains(k))
                .ToList();

            if (kelimeler.Count == 0 && !string.IsNullOrWhiteSpace(sonraki))
            {
                kelimeler = sonraki
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Select(k => k.Trim('.', ',', ':', ';', '-', '\'', '"'))
                    .Where(k => !string.IsNullOrWhiteSpace(k) && !HarcamaDolguKelimeler.Contains(k))
                    .ToList();
            }

            if (kelimeler.Count == 0)
                return islemTuru == "Gelir" ? "Genel Gelir" : "Genel Harcama";

            var secilen = !string.IsNullOrWhiteSpace(onceki) ? kelimeler.TakeLast(3) : kelimeler.Take(3);
            return IlkHarfiBuyut(string.Join(" ", secilen));
        }

        private static string GelirKategorisiTahminEt(string metin)
        {
            var k = metin.ToLower(TrCulture);
            if (SozcukVar(k, "burs")) return "Burs";
            if (k.Contains("maaş") || k.Contains("maas") || k.Contains("avans") || k.Contains("prim")) return "Maaş";
            if (k.Contains("freelance") || k.Contains("proje") || k.Contains("tasarım") || k.Contains("yazılım")) return "Freelance";
            if (k.Contains("harçlık") || k.Contains("harclik")) return "Harçlık";
            return "Freelance";
        }

        private static string HarcamaKategorisiTahminEt(string metin)
        {
            var k = metin.ToLower(TrCulture);
            if (k.Contains("kahve") || k.Contains("çay") || k.Contains("yemek") || k.Contains("market") || k.Contains("restoran")) return "Yeme-İçme";
            if (k.Contains("otobüs") || k.Contains("metro") || k.Contains("taksi") || k.Contains("benzin") || k.Contains("ulaşım")) return "Ulaşım";
            if (k.Contains("kitap") || k.Contains("kitab") || k.Contains("defter") || k.Contains("kurs") || k.Contains("eğitim")) return "Eğitim";
            return "Diğer";
        }

        private static string GorevBasligiTemizle(string parca)
        {
            var temiz = parca;
            // Başlangıçtaki zaman ve emir ifadelerini temizle
            temiz = Regex.Replace(temiz, @"^\s*(?:unutma|lütfen|sakın\s+unutma|bana)\s*[:,-]?\s*", "", RegexOptions.IgnoreCase);
            temiz = Regex.Replace(temiz, @"^\s*(?:bugün|bugun|yarın|yarin|öbür\s+gün|obur\s+gun|haftaya|pazartesi|salı|sali|çarşamba|carsamba|perşembe|persembe|cuma|cumartesi|pazar)" + GunEki + @"\s*(?:sabahı|sabahi|sabah|öğle|ogle|akşamı|aksami|akşam|aksam|gece)?\s*", "", RegexOptions.IgnoreCase);
            // Saat kalıplarını başlıktan çıkar
            temiz = SaatKolonRegex.Replace(temiz, " ");
            temiz = SaatEkRegex.Replace(temiz, " ");
            // Sondaki "diye görev koy / görev ekle / hatırlat / lazım" kalıplarını temizle
            temiz = Regex.Replace(temiz, @"\s+(?:diye\s+görev\s+koy|diye\s+gorev\s+koy|diye\s+görev\s+ekle|görev\s+koy|gorev\s+koy|görev\s+ekle|gorev\s+ekle|diye\s+hatırlat|hatırlat|hatirlat|lazım|gerekiyor|gerek|ekle)\s*\.?$", "", RegexOptions.IgnoreCase);
            temiz = Regex.Replace(temiz, @"\s{2,}", " ").Trim(' ', '.', ',', '-', ':');
            return IlkHarfiBuyut(string.IsNullOrWhiteSpace(temiz) ? parca.Trim() : temiz);
        }

        private static DateTime GorevTarihiTahminEt(string parcaKucuk)
        {
            if (parcaKucuk.Contains("öbür gün") || parcaKucuk.Contains("obur gun")) return DateTime.Today.AddDays(2);
            if (SozcukVar(parcaKucuk, "yarın") || SozcukVar(parcaKucuk, "yarin")) return DateTime.Today.AddDays(1);
            if (parcaKucuk.Contains("haftaya") || parcaKucuk.Contains("gelecek hafta")) return DateTime.Today.AddDays(7);

            foreach (var (desen, hedefGun) in GunDesenleri)
            {
                if (!desen.IsMatch(parcaKucuk)) continue;

                int fark = ((int)hedefGun - (int)DateTime.Today.DayOfWeek + 7) % 7;
                return DateTime.Today.AddDays(fark == 0 ? 7 : fark);
            }

            return DateTime.Today;
        }

        private static string? GorevSaatiTahminEt(string parcaKucuk)
        {
            var kolon = SaatKolonRegex.Match(parcaKucuk);
            if (kolon.Success &&
                int.TryParse(kolon.Groups["saat"].Value, out int h1) &&
                int.TryParse(kolon.Groups["dakika"].Value, out int m1))
            {
                return $"{h1:00}:{m1:00}";
            }

            var ek = SaatEkRegex.Match(parcaKucuk);
            if (ek.Success && int.TryParse(ek.Groups["saat"].Value, out int h2))
            {
                var donem = ek.Groups["donem"].Value.ToLower(TrCulture);
                if ((donem.Contains("akşam") || donem.Contains("aksam") || donem.Contains("gece")) && h2 >= 1 && h2 <= 11)
                {
                    h2 += 12;
                }
                else if (donem.Contains("öğle") || donem.Contains("ogle"))
                {
                    if (h2 >= 1 && h2 <= 6) h2 += 12;
                }
                return $"{h2:00}:00";
            }

            if (parcaKucuk.Contains("akşam") || parcaKucuk.Contains("aksam")) return "19:00";
            if (parcaKucuk.Contains("öğle") || parcaKucuk.Contains("ogle")) return "13:00";
            return null;
        }

        private static string GorevOnceligiTahminEt(string parcaKucuk)
        {
            if (GorevYuksekOncelik.Any(k => parcaKucuk.Contains(k))) return "Yuksek";
            if (GorevDusukOncelik.Any(k => parcaKucuk.Contains(k))) return "Dusuk";
            return "Orta";
        }

        private static string OdakYanitiSec(string kucukMesaj)
        {
            if (kucukMesaj.Contains("çok iş") || kucukMesaj.Contains("cok is") || kucukMesaj.Contains("yetişmeyecek"))
                return "Hepsini aynı anda düşünmek zihni yorar. Şu an sadece tek bir iş seç ve diğerlerini listede bırak; yalnızca 15 dakikalık ilk küçük adımı atman yeterli.";

            if (kucukMesaj.Contains("yorgun") || kucukMesaj.Contains("bunaldım") || kucukMesaj.Contains("bunaldim"))
                return "Kısa bir mola hakkın. 5 dakika ekrandan uzaklaşıp bir bardak su iç, döndüğünde sadece en küçük 15 dakikalık adımla devam edelim.";

            return "Sorun değil, derin bir nefes al. Açık sekmeleri azaltıp sadece tek bir göreve 15 dakikalık küçük bir başlangıç yapalım — bitirmek zorunda değilsin, sadece başla.";
        }

        private static bool SelamlamaMi(string kucukMesaj)
        {
            return kucukMesaj.StartsWith("merhaba") ||
                   kucukMesaj.StartsWith("selam") ||
                   kucukMesaj.StartsWith("günaydın") ||
                   kucukMesaj.StartsWith("iyi akşamlar") ||
                   kucukMesaj.StartsWith("hey");
        }

        private static string IlkHarfiBuyut(string metin)
        {
            if (string.IsNullOrWhiteSpace(metin)) return string.Empty;
            if (metin.Length == 1) return metin.ToUpper(TrCulture);
            return char.ToUpper(metin[0], TrCulture) + metin[1..];
        }
    }
}
