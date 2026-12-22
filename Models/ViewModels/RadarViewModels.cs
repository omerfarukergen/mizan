namespace Mizan.Models.ViewModels
{
    public class HamRadarOgesiDto
    {
        public int SiraNo { get; set; }
        public string Baslik { get; set; } = string.Empty;
        public string? Ozet { get; set; }
        public string Link { get; set; } = string.Empty;
        public string LinkHash { get; set; } = string.Empty;
        public string Kaynak { get; set; } = string.Empty;
        public string VarsayilanKategori { get; set; } = "Dunya";
        public int? IlgiAlaniId { get; set; }
        public string? IlgiAlaniAdi { get; set; }
        public DateTime YayinTarihi { get; set; } = DateTime.Now;
    }

    public class RadarTaramaSonucDto
    {
        public bool Basarili { get; set; } = true;
        public bool BeklemeSuresiAktif { get; set; }
        public int KalanSaniye { get; set; }
        public int ToplananHamSayisi { get; set; }
        public int YeniEklenenSayisi { get; set; }
        public int AiAnalizSayisi { get; set; }
        public int YerelAnalizSayisi { get; set; }
        public int KritikMailOgeSayisi { get; set; }
        public string? Mesaj { get; set; }
        public string? FallbackNedeni { get; set; }
        public DateTime TaramaZamani { get; set; } = DateTime.Now;
    }

    public class RadarIndexViewModel
    {
        public List<RadarOgesi> Ogeler { get; set; } = new();
        public List<IlgiAlani> IlgiAlanlari { get; set; } = new();

        // Filtreler
        public string? Kategori { get; set; }
        public string? Ara { get; set; }
        public int? MinPuan { get; set; }
        public bool SadeceOkunmamis { get; set; }
        public string Sirala { get; set; } = "onem"; // "onem" | "tarih"

        // Sayfalama
        public int Sayfa { get; set; } = 1;
        public int ToplamSayfa { get; set; } = 1;
        public int ToplamKayit { get; set; }

        // KPI Kartları
        public int BugunEklenenSayisi { get; set; }
        public int KritikFirsatSayisi { get; set; }
        public int SertifikaEgitimSayisi { get; set; }
        public int OkunmamisSayisi { get; set; }
        public int KaydedilenSayisi { get; set; }

        // Kullanıcı Radar Ayarları
        public string? KullaniciEmail { get; set; }
        public bool RadarMailAktif { get; set; } = true;
        public string RadarBultenSaati { get; set; } = "08:30";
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
        public DateTime? SonRadarTaramaTarihi { get; set; }
        public DateTime? SonRadarBultenTarihi { get; set; }
    }
}
