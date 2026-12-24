using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Mizan.Services;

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
        public int YeniEklenenSayisi { get; set; }
        public string? Mesaj { get; set; }
    }

    public class RadarViewModel
    {
        public List<RadarOgesi> Haberler { get; set; } = [];
        public DateTime? SonTarama { get; set; }

        public string? Kategori { get; set; }
        public string? Ara { get; set; }

        public int Sayfa { get; set; } = 1;
        public int ToplamSayfa { get; set; } = 1;

        /// <summary>Süzülmemiş listelerin sayıları; anahtar, kategori süzgecinin adıdır ("" hepsi).</summary>
        public Dictionary<string, int> Sayilar { get; set; } = [];

        public IEnumerable<IGrouping<string, RadarOgesi>> Gruplar => Haberler.GroupBy(h => BicimHelper.GecmisGrubu(h.YayinTarihi));
    }

    public class BultenViewModel
    {
        public bool RadarMailAktif { get; set; }
        public bool RadarSabahAktif { get; set; }
        public TimeOnly RadarSabahSaat { get; set; }
        public bool RadarOgleAktif { get; set; }
        public TimeOnly RadarOgleSaat { get; set; }
        public bool RadarAksamAktif { get; set; }
        public TimeOnly RadarAksamSaat { get; set; }

        public bool RadarKritikMailAktif { get; set; }

        [Range(1, 10, ErrorMessage = "1 ile 10 arasında bir puan yaz.")]
        public int RadarKritikEsik { get; set; }

        [Range(5, 1440, ErrorMessage = "5 ile 1440 dakika arasında bir süre yaz.")]
        public int KritikMailBeklemeDakika { get; set; }

        public bool RadarGlobalKaynakAktif { get; set; }

        [BindNever]
        public string? Email { get; set; }

        [BindNever]
        public DateTime? SonBulten { get; set; }
    }
}
