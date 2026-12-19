using System.Globalization;
using System.Text.RegularExpressions;
using Mizan.Models.ViewModels;

namespace Mizan.Services
{
    /// <summary>
    /// 1. Aşama - Harici API bağımlılığı olmadan yerel olarak çalışan akıllı yedek asistan servisi.
    /// Regex ve anahtar kelime kalıplarıyla harcama, görev ve odak desteği üretir.
    /// </summary>
    public class YerelAsistanService : IAsistanService
    {
        private static readonly CultureInfo TrCulture = new("tr-TR");

        // Örn: "Kahve 140 TL", "Öğle yemeği 250 lira", "Market 45.50₺", "45,50 tl çay"
        private static readonly Regex HarcamaRegex = new(
            @"(?<tutar>\d+(?:[.,]\d{1,2})?)\s*(?:tl|₺|lira|türk\s*lirası)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly string[] GorevAnahtarKelimeleri =
        {
            "yarın", "akşam", "bugün", "lazım", "bitir", "unutma", "teslim",
            "hazırla", "yap", "gönder", "ara", "oku", "çalış", "kontrol",
            "planla", "toplantı", "ödev", "sunum", "sınav", "mail", "rapor",
            "güncelle", "düzenle", "tamamla", "al", "öde"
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
            "acil", "hemen", "teslim", "sınav", "sunum", "mutlaka", "önemli", "kritik"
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
            "ödedim", "aldım", "tuttum", "tuttu", "gitti", "kadar", "da", "de", "ile", "yattı", "yatti"
        };

        public Task<AsistanYanitDto> MesajAnalizEtAsync(string mesaj)
        {
            var yanit = new AsistanYanitDto();

            if (string.IsNullOrWhiteSpace(mesaj))
            {
                yanit.YanitMetni = "Dinliyorum. Bir harcama, görev ya da aklındaki bir düşünceyi tek satırda yazabilirsin.";
                return Task.FromResult(yanit);
            }

            var temizMesaj = mesaj.Trim();
            var kucukMesaj = temizMesaj.ToLower(TrCulture);

            // Cümleyi virgül, noktalı virgül, yeni satır veya " ve " ile parçalara ayır
            var parcalar = Regex.Split(temizMesaj, @"(?:[,;\n]+|\s+ve\s+|\s+bir\s+de\s+|\s+ayrıca\s+)", RegexOptions.IgnoreCase)
                .Select(p => p.Trim())
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .ToList();

            foreach (var parca in parcalar)
            {
                var harcamaEslesmeleri = HarcamaRegex.Matches(parca);

                if (harcamaEslesmeleri.Count > 0)
                {
                    foreach (Match match in harcamaEslesmeleri)
                    {
                        var tutarStr = match.Groups["tutar"].Value.Replace(',', '.');
                        if (decimal.TryParse(tutarStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var tutar) && tutar > 0)
                        {
                            var oncekiMetin = parca[..match.Index].Trim();
                            var sonrakiMetin = parca[(match.Index + match.Length)..].Trim();

                            var parcaKucukHarcama = parca.ToLower(TrCulture);
                            var islemTuru = GelirAnahtarKelimeleri.Any(k => parcaKucukHarcama.Contains(k)) ? "Gelir" : "Gider";
                            var baslik = HarcamaBasligiCikar(oncekiMetin, sonrakiMetin, islemTuru);
                            var kategori = islemTuru == "Gelir"
                                ? GelirKategorisiTahminEt(baslik + " " + parca)
                                : HarcamaKategorisiTahminEt(baslik + " " + parca);
                            var tarih = parcaKucukHarcama.Contains("dün")
                                ? DateTime.Today.AddDays(-1)
                                : DateTime.Today;

                            yanit.OnerilenHarcamalar.Add(new OnerilenHarcamaDto
                            {
                                Baslik = baslik,
                                Tutar = tutar,
                                IslemTuru = islemTuru,
                                TahminiKategori = kategori,
                                Tarih = tarih
                            });
                        }
                    }

                    // Aynı parçada harcama dışında bir görev kalıbı da varsa yakala (nadir durumlar)
                    continue;
                }

                // Harcama içermeyen parçada görev kontrolü
                var parcaKucuk = parca.ToLower(TrCulture);
                bool odakCumlesiMi = OdakStresKelimeleri.Any(k => parcaKucuk.Contains(k));
                if (!odakCumlesiMi && GorevAnahtarKelimeleri.Any(k => parcaKucuk.Contains(k)))
                {
                    var gorevBaslik = GorevBasligiTemizle(parca);
                    if (!string.IsNullOrWhiteSpace(gorevBaslik) && gorevBaslik.Length >= 3)
                    {
                        yanit.OnerilenGorevler.Add(new OnerilenGorevDto
                        {
                            Baslik = gorevBaslik,
                            TahminiSonTarih = GorevTarihiTahminEt(parcaKucuk),
                            Oncelik = GorevOnceligiTahminEt(parcaKucuk)
                        });
                    }
                }
            }

            // Yanıt metnini oluştur
            bool odakDestegiGerekli = OdakStresKelimeleri.Any(k => kucukMesaj.Contains(k));
            bool kayitVar = yanit.OnerilenHarcamalar.Any() || yanit.OnerilenGorevler.Any();

            if (odakDestegiGerekli)
            {
                var odakMesaji = OdakYanitiSec(kucukMesaj);
                yanit.YanitMetni = kayitVar
                    ? $"{odakMesaji} Ayrıca bahsettiğin kayıtları aşağıda hazırladım, istersen tek tıkla ekleyebilirsin."
                    : odakMesaji;
            }
            else if (kayitVar)
            {
                yanit.YanitMetni = "Kayıtlarını hazırladım, onaylayıp ekleyebilirsin.";
            }
            else if (SelamlamaMi(kucukMesaj))
            {
                yanit.YanitMetni = "Merhaba, zihnini sadeleştirmeye hazırım. Örneğin \"Kahve 140 TL, yarın sunumu bitir\" yazabilir veya odaklanmak için destek isteyebilirsin.";
            }
            else
            {
                yanit.YanitMetni = "Notunu aldım. Harcama için tutar (ör. \"Kahve 140 TL\"), görev için eylem/zaman (ör. \"Yarın raporu bitir\") yazarsan tek tıkla kaydedilebilir öneriler hazırlayabilirim.";
            }

            return Task.FromResult(yanit);
        }

        private static string HarcamaBasligiCikar(string onceki, string sonraki, string islemTuru)
        {
            var kaynak = !string.IsNullOrWhiteSpace(onceki) ? onceki : sonraki;
            if (string.IsNullOrWhiteSpace(kaynak))
                return islemTuru == "Gelir" ? "Genel Gelir" : "Genel Harcama";

            var kelimeler = kaynak
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .Select(k => k.Trim('.', ',', ':', ';', '-', '\'', '"'))
                .Where(k => !string.IsNullOrWhiteSpace(k) && !HarcamaDolguKelimeler.Contains(k))
                .ToList();

            if (kelimeler.Count == 0)
                return islemTuru == "Gelir" ? "Genel Gelir" : "Genel Harcama";

            var secilen = !string.IsNullOrWhiteSpace(onceki)
                ? kelimeler.TakeLast(3)
                : kelimeler.Take(3);

            var sonuc = string.Join(" ", secilen);
            return IlkHarfiBuyut(sonuc);
        }

        private static string GelirKategorisiTahminEt(string metin)
        {
            var k = metin.ToLower(TrCulture);
            if (k.Contains("burs")) return "Burs";
            if (k.Contains("maaş") || k.Contains("maas") || k.Contains("avans") || k.Contains("prim")) return "Maaş";
            if (k.Contains("freelance") || k.Contains("proje") || k.Contains("tasarım") || k.Contains("yazılım")) return "Freelance";
            if (k.Contains("harçlık") || k.Contains("harclik")) return "Harçlık";
            return "Freelance";
        }

        private static string HarcamaKategorisiTahminEt(string metin)
        {
            var k = metin.ToLower(TrCulture);

            if (k.Contains("kahve") || k.Contains("çay") || k.Contains("yemek") || k.Contains("öğle") ||
                k.Contains("akşam") || k.Contains("kahvaltı") || k.Contains("market") || k.Contains("su") ||
                k.Contains("tost") || k.Contains("pizza") || k.Contains("burger") || k.Contains("restoran") ||
                k.Contains("tatlı") || k.Contains("fırın") || k.Contains("simit"))
                return "Yeme-İçme";

            if (k.Contains("otobüs") || k.Contains("metro") || k.Contains("taksi") || k.Contains("uber") ||
                k.Contains("benzin") || k.Contains("yakıt") || k.Contains("bilet") || k.Contains("uçak") ||
                k.Contains("tramvay") || k.Contains("vapur") || k.Contains("dolmuş") || k.Contains("ulaşım") ||
                k.Contains("kart dolum") || k.Contains("akbil"))
                return "Ulaşım";

            if (k.Contains("kitap") || k.Contains("defter") || k.Contains("kalem") || k.Contains("kurs") ||
                k.Contains("udemy") || k.Contains("fotokopi") || k.Contains("kırtasiye") || k.Contains("eğitim"))
                return "Eğitim";

            return "Diğer";
        }

        private static string GorevBasligiTemizle(string parca)
        {
            var temiz = Regex.Replace(parca, @"^\s*(?:unutma|lütfen|sakın\s+unutma)\s*[:,-]?\s*", "", RegexOptions.IgnoreCase);
            temiz = Regex.Replace(temiz, @"\s+(?:lazım|gerekiyor|gerek)\s*\.?$", "", RegexOptions.IgnoreCase);
            temiz = temiz.Trim(' ', '.', ',', '-', ':');
            return IlkHarfiBuyut(temiz);
        }

        private static DateTime GorevTarihiTahminEt(string parcaKucuk)
        {
            if (parcaKucuk.Contains("yarın") || parcaKucuk.Contains("yarin"))
                return DateTime.Today.AddDays(1);

            if (parcaKucuk.Contains("haftaya") || parcaKucuk.Contains("gelecek hafta"))
                return DateTime.Today.AddDays(7);

            return DateTime.Today;
        }

        private static string GorevOnceligiTahminEt(string parcaKucuk)
        {
            if (GorevYuksekOncelik.Any(k => parcaKucuk.Contains(k)))
                return "Yuksek";

            if (GorevDusukOncelik.Any(k => parcaKucuk.Contains(k)))
                return "Dusuk";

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
