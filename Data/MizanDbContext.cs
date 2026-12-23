using Microsoft.EntityFrameworkCore;
using Mizan.Models;

namespace Mizan.Data
{
    public class MizanDbContext : DbContext
    {
        public MizanDbContext(DbContextOptions<MizanDbContext> options) : base(options)
        {
        }

        public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
        public DbSet<Kategori> Kategoriler => Set<Kategori>();
        public DbSet<NotKaydi> Notlar => Set<NotKaydi>();
        public DbSet<NotGorsel> NotGorselleri => Set<NotGorsel>();
        public DbSet<Gorev> Gorevler => Set<Gorev>();
        public DbSet<Harcama> Harcamalar => Set<Harcama>();
        public DbSet<AjandaMesaji> AjandaMesajlari => Set<AjandaMesaji>();
        public DbSet<Aliskanlik> Aliskanliklar => Set<Aliskanlik>();
        public DbSet<AliskanlikKayit> AliskanlikKayitlari => Set<AliskanlikKayit>();
        public DbSet<OdakOturumu> OdakOturumlari => Set<OdakOturumu>();
        public DbSet<TekrarEdenIslem> TekrarEdenIslemler => Set<TekrarEdenIslem>();
        public DbSet<FinansHedef> FinansHedefleri => Set<FinansHedef>();
        public DbSet<GelenKutusuKaydi> GelenKutusu => Set<GelenKutusuKaydi>();
        public DbSet<GunSonuOzeti> GunSonuOzetleri => Set<GunSonuOzeti>();
        public DbSet<OnemliGun> OnemliGunler => Set<OnemliGun>();
        public DbSet<AltGorev> AltGorevler => Set<AltGorev>();
        public DbSet<Bildirim> Bildirimler => Set<Bildirim>();
        public DbSet<YerImi> YerImleri => Set<YerImi>();
        public DbSet<IlgiAlani> IlgiAlanlari => Set<IlgiAlani>();
        public DbSet<RadarOgesi> RadarOgeleri => Set<RadarOgesi>();
        public DbSet<KullaniciButceLimiti> KullaniciButceLimitleri => Set<KullaniciButceLimiti>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Kullanici>()
                .HasIndex(k => k.KullaniciAdi)
                .IsUnique();

            modelBuilder.Entity<Kullanici>()
                .Property(k => k.Parola)
                .HasMaxLength(256);

            modelBuilder.Entity<Kullanici>()
                .Property(k => k.AylikTasarrufHedefi)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<Kullanici>()
                .Property(k => k.ParaBirimi)
                .HasDefaultValue("₺");

            modelBuilder.Entity<Kullanici>()
                .Property(k => k.EmailHatirlatmaAktif)
                .HasDefaultValue(true);

            modelBuilder.Entity<Kullanici>()
                .Property(k => k.TarayiciBildirimAktif)
                .HasDefaultValue(true);

            modelBuilder.Entity<Kullanici>()
                .Property(k => k.RadarMailAktif)
                .HasDefaultValue(true);

            modelBuilder.Entity<Kullanici>()
                .Property(k => k.RadarBultenSaati)
                .HasDefaultValue("08:30");

            modelBuilder.Entity<Kullanici>()
                .Property(k => k.RadarKritikEsik)
                .HasDefaultValue(8);

            modelBuilder.Entity<Kullanici>()
                .Property(k => k.RadarKritikMailAktif)
                .HasDefaultValue(true);

            modelBuilder.Entity<Kullanici>()
                .Property(k => k.RadarGlobalKaynakAktif)
                .HasDefaultValue(true);

            modelBuilder.Entity<Kullanici>()
                .Property(k => k.RadarSabahAktif)
                .HasDefaultValue(true);

            modelBuilder.Entity<Kullanici>()
                .Property(k => k.RadarSabahSaat)
                .HasDefaultValue("08:30");

            modelBuilder.Entity<Kullanici>()
                .Property(k => k.RadarOgleAktif)
                .HasDefaultValue(true);

            modelBuilder.Entity<Kullanici>()
                .Property(k => k.RadarOgleSaat)
                .HasDefaultValue("13:00");

            modelBuilder.Entity<Kullanici>()
                .Property(k => k.RadarAksamAktif)
                .HasDefaultValue(true);

            modelBuilder.Entity<Kullanici>()
                .Property(k => k.RadarAksamSaat)
                .HasDefaultValue("19:30");

            modelBuilder.Entity<Kullanici>()
                .Property(k => k.KritikMailBeklemeDakika)
                .HasDefaultValue(60);

            modelBuilder.Entity<Kategori>()
                .Property(k => k.AylikButceLimiti)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<Kategori>()
                .HasOne(k => k.Kullanici)
                .WithMany(u => u.OzelKategoriler)
                .HasForeignKey(k => k.KullaniciId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<NotKaydi>()
                .HasOne(n => n.Kategori)
                .WithMany(k => k.Notlar)
                .HasForeignKey(n => n.KategoriId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<NotKaydi>()
                .HasOne(n => n.Kullanici)
                .WithMany(u => u.Notlar)
                .HasForeignKey(n => n.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<NotGorsel>()
                .HasOne(ng => ng.NotKaydi)
                .WithMany(n => n.Gorseller)
                .HasForeignKey(ng => ng.NotKaydiId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Gorev>()
                .HasOne(g => g.Kategori)
                .WithMany(k => k.Gorevler)
                .HasForeignKey(g => g.KategoriId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Gorev>()
                .HasOne(g => g.Kullanici)
                .WithMany(u => u.Gorevler)
                .HasForeignKey(g => g.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Gorev>()
                .HasOne(g => g.NotKaydi)
                .WithMany()
                .HasForeignKey(g => g.NotKaydiId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<AltGorev>()
                .HasOne(ag => ag.Gorev)
                .WithMany(g => g.AltGorevler)
                .HasForeignKey(ag => ag.GorevId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Bildirim>()
                .HasOne(b => b.Kullanici)
                .WithMany(u => u.Bildirimler)
                .HasForeignKey(b => b.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<YerImi>()
                .HasOne(y => y.Kullanici)
                .WithMany(u => u.YerImleri)
                .HasForeignKey(y => y.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Harcama>()
                .Property(h => h.Tutar)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<Harcama>()
                .Property(h => h.IslemTuru)
                .HasDefaultValue("Gider");

            modelBuilder.Entity<Harcama>()
                .HasOne(h => h.Kategori)
                .WithMany(k => k.Harcamalar)
                .HasForeignKey(h => h.KategoriId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Harcama>()
                .HasOne(h => h.Kullanici)
                .WithMany(u => u.Harcamalar)
                .HasForeignKey(h => h.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Harcama>()
                .HasOne(h => h.TekrarEdenIslem)
                .WithMany()
                .HasForeignKey(h => h.TekrarEdenIslemId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<AjandaMesaji>()
                .HasOne(m => m.Kullanici)
                .WithMany(u => u.AjandaMesajlari)
                .HasForeignKey(m => m.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Aliskanlik>()
                .HasOne(a => a.Kullanici)
                .WithMany(u => u.Aliskanliklar)
                .HasForeignKey(a => a.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<AliskanlikKayit>()
                .HasOne(ak => ak.Aliskanlik)
                .WithMany(a => a.Kayitlar)
                .HasForeignKey(ak => ak.AliskanlikId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<AliskanlikKayit>()
                .HasIndex(ak => new { ak.AliskanlikId, ak.Tarih })
                .IsUnique();

            modelBuilder.Entity<OdakOturumu>()
                .HasOne(o => o.Kullanici)
                .WithMany(u => u.OdakOturumlari)
                .HasForeignKey(o => o.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<OdakOturumu>()
                .HasOne(o => o.Gorev)
                .WithMany()
                .HasForeignKey(o => o.GorevId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<TekrarEdenIslem>()
                .Property(t => t.Tutar)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<TekrarEdenIslem>()
                .HasOne(t => t.Kategori)
                .WithMany(k => k.TekrarEdenIslemler)
                .HasForeignKey(t => t.KategoriId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<TekrarEdenIslem>()
                .HasOne(t => t.Kullanici)
                .WithMany(u => u.TekrarEdenIslemler)
                .HasForeignKey(t => t.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<FinansHedef>()
                .Property(f => f.HedefTutar)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<FinansHedef>()
                .Property(f => f.BirikenTutar)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<FinansHedef>()
                .HasOne(f => f.Kullanici)
                .WithMany(u => u.FinansHedefleri)
                .HasForeignKey(f => f.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<GelenKutusuKaydi>()
                .HasOne(g => g.Kullanici)
                .WithMany(u => u.GelenKutusuKayitlari)
                .HasForeignKey(g => g.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<GunSonuOzeti>()
                .HasOne(g => g.Kullanici)
                .WithMany(u => u.GunSonuOzetleri)
                .HasForeignKey(g => g.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<GunSonuOzeti>()
                .HasIndex(g => new { g.KullaniciId, g.Tarih })
                .IsUnique();

            modelBuilder.Entity<OnemliGun>()
                .HasOne(o => o.Kullanici)
                .WithMany(u => u.OnemliGunler)
                .HasForeignKey(o => o.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);

            // V6: Mizan Radar
            modelBuilder.Entity<IlgiAlani>()
                .HasOne(i => i.Kullanici)
                .WithMany(u => u.IlgiAlanlari)
                .HasForeignKey(i => i.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RadarOgesi>()
                .HasOne(r => r.Kullanici)
                .WithMany(u => u.RadarOgeleri)
                .HasForeignKey(r => r.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<RadarOgesi>()
                .HasOne(r => r.IlgiAlani)
                .WithMany(i => i.RadarOgeleri)
                .HasForeignKey(r => r.IlgiAlaniId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<RadarOgesi>()
                .Property(r => r.LinkHash)
                .HasMaxLength(64);

            modelBuilder.Entity<RadarOgesi>()
                .HasIndex(r => new { r.KullaniciId, r.LinkHash });

            // V8: Kullanıcıya özel bütçe limitleri
            modelBuilder.Entity<KullaniciButceLimiti>()
                .HasOne(b => b.Kullanici)
                .WithMany()
                .HasForeignKey(b => b.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<KullaniciButceLimiti>()
                .HasOne(b => b.Kategori)
                .WithMany()
                .HasForeignKey(b => b.KategoriId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<KullaniciButceLimiti>()
                .HasIndex(b => new { b.KullaniciId, b.KategoriId })
                .IsUnique();

            // Seed Data
            var baseDate = new DateTime(2026, 12, 19, 9, 0, 0);

            modelBuilder.Entity<Kullanici>().HasData(
                new Kullanici
                {
                    Id = 1,
                    KullaniciAdi = "admin",
                    Parola = "1234",
                    AdSoyad = "Mizan Yönetici",
                    Email = "admin@mizan.local",
                    Unvan = "Sistem Yöneticisi",
                    ParaBirimi = "₺",
                    AylikTasarrufHedefi = 2500m,
                    KayitTarihi = new DateTime(2026, 12, 1, 9, 0, 0),
                    EmailHatirlatmaAktif = true,
                    TarayiciBildirimAktif = true,
                    RadarMailAktif = true,
                    RadarBultenSaati = "08:30",
                    RadarKritikEsik = 8,
                    RadarKritikMailAktif = true,
                    RadarGlobalKaynakAktif = true,
                    RadarSabahAktif = true,
                    RadarSabahSaat = "08:30",
                    RadarOgleAktif = true,
                    RadarOgleSaat = "13:00",
                    RadarAksamAktif = true,
                    RadarAksamSaat = "19:30",
                    KritikMailBeklemeDakika = 60,
                    Rol = "Admin",
                    Durum = 1
                },
                new Kullanici
                {
                    Id = 2,
                    KullaniciAdi = "kullanici",
                    Parola = "1234",
                    AdSoyad = "Ahmet Yılmaz",
                    Email = "ahmet@mizan.local",
                    Unvan = "YBS Öğrencisi",
                    ParaBirimi = "₺",
                    AylikTasarrufHedefi = 1000m,
                    KayitTarihi = new DateTime(2026, 12, 1, 9, 0, 0),
                    EmailHatirlatmaAktif = true,
                    TarayiciBildirimAktif = true,
                    RadarMailAktif = true,
                    RadarBultenSaati = "08:30",
                    RadarKritikEsik = 8,
                    RadarKritikMailAktif = true,
                    RadarGlobalKaynakAktif = true,
                    RadarSabahAktif = true,
                    RadarSabahSaat = "08:30",
                    RadarOgleAktif = true,
                    RadarOgleSaat = "13:00",
                    RadarAksamAktif = true,
                    RadarAksamSaat = "19:30",
                    KritikMailBeklemeDakika = 60,
                    Rol = "User",
                    Durum = 1
                }
            );

            modelBuilder.Entity<Kategori>().HasData(
                new Kategori { Id = 1, KategoriAdi = "Ders Notları", Tur = "Not", Ikon = "📚", Renk = "#60a5fa", Durum = 1 },
                new Kategori { Id = 2, KategoriAdi = "Fikirler", Tur = "Not", Ikon = "💡", Renk = "#fbbf24", Durum = 1 },
                new Kategori { Id = 3, KategoriAdi = "Kişisel", Tur = "Not", Ikon = "🌿", Renk = "#34d399", Durum = 1 },
                new Kategori { Id = 4, KategoriAdi = "Okul", Tur = "Gorev", Ikon = "🎓", Renk = "#60a5fa", Durum = 1 },
                new Kategori { Id = 5, KategoriAdi = "Kişisel", Tur = "Gorev", Ikon = "🌿", Renk = "#34d399", Durum = 1 },
                new Kategori { Id = 6, KategoriAdi = "Proje", Tur = "Gorev", Ikon = "💻", Renk = "#a78bfa", Durum = 1 },
                new Kategori { Id = 7, KategoriAdi = "Yeme-İçme", Tur = "Harcama", Ikon = "☕", Renk = "#fbbf24", AylikButceLimiti = 3000m, Durum = 1 },
                new Kategori { Id = 8, KategoriAdi = "Ulaşım", Tur = "Harcama", Ikon = "🚌", Renk = "#60a5fa", AylikButceLimiti = 1200m, Durum = 1 },
                new Kategori { Id = 9, KategoriAdi = "Eğitim", Tur = "Harcama", Ikon = "📚", Renk = "#a78bfa", AylikButceLimiti = 1500m, Durum = 1 },
                new Kategori { Id = 10, KategoriAdi = "Diğer", Tur = "Harcama", Ikon = "🏷️", Renk = "#94a3b8", AylikButceLimiti = 1000m, Durum = 1 },
                // Gelir kategorileri (mevcut kullanıcı kayıtlarıyla çakışmaması için 101+ ID)
                new Kategori { Id = 101, KategoriAdi = "Burs", Tur = "Gelir", Ikon = "🎓", Renk = "#34d399", Durum = 1 },
                new Kategori { Id = 102, KategoriAdi = "Maaş", Tur = "Gelir", Ikon = "💰", Renk = "#34d399", Durum = 1 },
                new Kategori { Id = 103, KategoriAdi = "Freelance", Tur = "Gelir", Ikon = "💼", Renk = "#38bdf8", Durum = 1 },
                new Kategori { Id = 104, KategoriAdi = "Harçlık", Tur = "Gelir", Ikon = "🎁", Renk = "#fbbf24", Durum = 1 }
            );

            modelBuilder.Entity<NotKaydi>().HasData(
                new NotKaydi
                {
                    Id = 1,
                    Baslik = "Haftalık Odak Planı",
                    Icerik = "Bu hafta dikkatimi dağıtan bildirimleri kapatıp günde en az iki 45 dakikalık derin çalışma bloğu ayıracağım.\n\n- Sabah ilk iş: En zor görevi 15 dakikalık küçük bir adımla başlat.\n- Öğleden sonra: Ders notlarını temize çek.\n- Akşam: Günlük harcamaları ve yarının 3 önceliğini Mizan'a işle.",
                    OlusturmaTarihi = baseDate.AddDays(-2),
                    GuncellemeTarihi = baseDate,
                    SabitlendiMi = true,
                    Durum = 1,
                    KategoriId = 3,
                    KullaniciId = 1
                },
                new NotKaydi
                {
                    Id = 2,
                    Baslik = "ASP.NET Core MVC Mimari Notları",
                    Icerik = "Dependency Injection ile servisleri arayüzler üzerinden tanımlamak test edilebilirliği ve genişletilebilirliği artırır.\n\nViewComponent'ler, Layout içinde veritabanı verisi göstermek için Partial View'lara göre çok daha temiz bir çözümdür.",
                    OlusturmaTarihi = baseDate.AddDays(-1),
                    GuncellemeTarihi = baseDate.AddHours(-3),
                    SabitlendiMi = false,
                    Durum = 1,
                    KategoriId = 1,
                    KullaniciId = 1
                },
                new NotKaydi
                {
                    Id = 3,
                    Baslik = "Sade Çalışma Rutini",
                    Icerik = "Masada sadece su, defter ve açık olan tek bir sekme.\n\nOdaklanmakta zorlandığında 15 dakikalık bir zamanlayıcı aç ve yalnızca ilk paragrafı yaz.",
                    OlusturmaTarihi = baseDate.AddDays(-1),
                    GuncellemeTarihi = baseDate,
                    SabitlendiMi = true,
                    Durum = 1,
                    KategoriId = 2,
                    KullaniciId = 2
                }
            );

            modelBuilder.Entity<Gorev>().HasData(
                new Gorev { Id = 1, Baslik = "Proje sunum slaytlarını tamamla", Aciklama = "Mimari diyagram ve canlı demo akışını son kez kontrol et.", SonTarih = baseDate.Date, Oncelik = "Yuksek", TamamlandiMi = false, MailGonderildiMi = false, Durum = 1, KategoriId = 6, KullaniciId = 1 },
                new Gorev { Id = 2, Baslik = "Veritabanı yedekleme notlarını oku", Aciklama = "EF Core migration komutlarını özetle.", SonTarih = baseDate.Date.AddDays(1), Oncelik = "Orta", TamamlandiMi = false, MailGonderildiMi = false, Durum = 1, KategoriId = 4, KullaniciId = 1 },
                new Gorev { Id = 3, Baslik = "Haftalık bütçe kontrolü yap", Aciklama = "Bu ayki yeme-içme ve ulaşım fişlerini gözden geçir.", SonTarih = baseDate.Date, Oncelik = "Dusuk", TamamlandiMi = true, MailGonderildiMi = false, Durum = 1, KategoriId = 5, KullaniciId = 1 },
                new Gorev { Id = 4, Baslik = "Ders ödevini teslim et", Aciklama = "PDF çıktısını sisteme yükle.", SonTarih = baseDate.Date.AddDays(1), Oncelik = "Yuksek", TamamlandiMi = false, MailGonderildiMi = false, Durum = 1, KategoriId = 4, KullaniciId = 2 },
                new Gorev { Id = 5, Baslik = "30 dakika kitap oku", Aciklama = "Akşam ekranı kapattıktan sonra.", SonTarih = baseDate.Date, Oncelik = "Dusuk", TamamlandiMi = false, MailGonderildiMi = false, Durum = 1, KategoriId = 5, KullaniciId = 2 }
            );

            modelBuilder.Entity<Harcama>().HasData(
                new Harcama { Id = 1, Baslik = "Filtre Kahve", Tutar = 140.00m, IslemTuru = "Gider", Tarih = baseDate.Date, Durum = 1, KategoriId = 7, KullaniciId = 1 },
                new Harcama { Id = 2, Baslik = "Aylık Ulaşım Kartı Dolumu", Tutar = 750.00m, IslemTuru = "Gider", Tarih = baseDate.Date.AddDays(-3), Durum = 1, KategoriId = 8, KullaniciId = 1 },
                new Harcama { Id = 3, Baslik = "Temiz Kod Kitabı", Tutar = 385.50m, IslemTuru = "Gider", Tarih = baseDate.Date.AddDays(-5), Durum = 1, KategoriId = 9, KullaniciId = 1 },
                new Harcama { Id = 4, Baslik = "Öğle Yemeği", Tutar = 260.00m, IslemTuru = "Gider", Tarih = baseDate.Date, Durum = 1, KategoriId = 7, KullaniciId = 2 },
                new Harcama { Id = 5, Baslik = "Metro & Otobüs", Tutar = 95.00m, IslemTuru = "Gider", Tarih = baseDate.Date.AddDays(-1), Durum = 1, KategoriId = 8, KullaniciId = 2 },
                new Harcama { Id = 101, Baslik = "Aylık Burs Ödemesi", Tutar = 4500.00m, IslemTuru = "Gelir", Tarih = baseDate.Date.AddDays(-10), Durum = 1, KategoriId = 101, KullaniciId = 1 },
                new Harcama { Id = 102, Baslik = "Freelance Arayüz Tasarımı", Tutar = 3200.00m, IslemTuru = "Gelir", Tarih = baseDate.Date.AddDays(-4), Durum = 1, KategoriId = 103, KullaniciId = 1 },
                new Harcama { Id = 103, Baslik = "Aylık Burs", Tutar = 3000.00m, IslemTuru = "Gelir", Tarih = baseDate.Date.AddDays(-8), Durum = 1, KategoriId = 101, KullaniciId = 2 }
            );

            modelBuilder.Entity<AjandaMesaji>().HasData(
                new AjandaMesaji { Id = 1, Icerik = "Merhaba, ben Mizan. Aklındakileri tek satırda yazabilirsin: örneğin \"Kahve 140 TL, burs yattı 3000 TL, yarın sunumu bitir\".", Gonderen = "Asistan", Tarih = baseDate, KullaniciId = 1 },
                new AjandaMesaji { Id = 2, Icerik = "Merhaba, ben Mizan. Gelir, gider, görev ya da gün içi odak desteğin için buradayım.", Gonderen = "Asistan", Tarih = baseDate, KullaniciId = 2 }
            );

            modelBuilder.Entity<Aliskanlik>().HasData(
                new Aliskanlik { Id = 1, Ad = "2L Su İç", Ikon = "💧", HedefGunSayisi = 30, Durum = 1, KullaniciId = 1 },
                new Aliskanlik { Id = 2, Ad = "20 dk Kitap Oku", Ikon = "📖", HedefGunSayisi = 21, Durum = 1, KullaniciId = 1 },
                new Aliskanlik { Id = 3, Ad = "Derin Çalışma", Ikon = "🎯", HedefGunSayisi = 30, Durum = 1, KullaniciId = 1 },
                new Aliskanlik { Id = 4, Ad = "Sabah Yürüyüşü", Ikon = "🚶", HedefGunSayisi = 21, Durum = 1, KullaniciId = 2 },
                new Aliskanlik { Id = 5, Ad = "30 dk Kod Pratiği", Ikon = "⌨️", HedefGunSayisi = 30, Durum = 1, KullaniciId = 2 }
            );

            modelBuilder.Entity<AliskanlikKayit>().HasData(
                new AliskanlikKayit { Id = 1, AliskanlikId = 1, Tarih = baseDate.Date.AddDays(-3), TamamlandiMi = true },
                new AliskanlikKayit { Id = 2, AliskanlikId = 1, Tarih = baseDate.Date.AddDays(-2), TamamlandiMi = true },
                new AliskanlikKayit { Id = 3, AliskanlikId = 1, Tarih = baseDate.Date.AddDays(-1), TamamlandiMi = true },
                new AliskanlikKayit { Id = 4, AliskanlikId = 1, Tarih = baseDate.Date, TamamlandiMi = true },
                new AliskanlikKayit { Id = 5, AliskanlikId = 2, Tarih = baseDate.Date.AddDays(-2), TamamlandiMi = true },
                new AliskanlikKayit { Id = 6, AliskanlikId = 2, Tarih = baseDate.Date.AddDays(-1), TamamlandiMi = true },
                new AliskanlikKayit { Id = 7, AliskanlikId = 3, Tarih = baseDate.Date.AddDays(-1), TamamlandiMi = true },
                new AliskanlikKayit { Id = 8, AliskanlikId = 4, Tarih = baseDate.Date.AddDays(-1), TamamlandiMi = true },
                new AliskanlikKayit { Id = 9, AliskanlikId = 5, Tarih = baseDate.Date, TamamlandiMi = true }
            );

            modelBuilder.Entity<OdakOturumu>().HasData(
                new OdakOturumu { Id = 1, Mod = "Pomodoro", SureDakika = 25, BaslangicZamani = baseDate.AddHours(1), BitisZamani = baseDate.AddHours(1).AddMinutes(25), GorevId = 1, KullaniciId = 1 },
                new OdakOturumu { Id = 2, Mod = "GeriSayim", SureDakika = 45, BaslangicZamani = baseDate.AddDays(-1).AddHours(2), BitisZamani = baseDate.AddDays(-1).AddHours(2).AddMinutes(45), GorevId = 2, KullaniciId = 1 },
                new OdakOturumu { Id = 3, Mod = "Pomodoro", SureDakika = 25, BaslangicZamani = baseDate.AddHours(2), BitisZamani = baseDate.AddHours(2).AddMinutes(25), GorevId = 4, KullaniciId = 2 }
            );

            // V3 Seed Data
            modelBuilder.Entity<TekrarEdenIslem>().HasData(
                new TekrarEdenIslem { Id = 1, Baslik = "Aylık Burs", Tutar = 4500m, IslemTuru = "Gelir", Periyot = "Aylik", IslemGunu = 6, SonIslenmeTarihi = new DateTime(2026, 12, 6), AktifMi = true, Durum = 1, KategoriId = 101, KullaniciId = 1 },
                new TekrarEdenIslem { Id = 2, Baslik = "Yurt / Kira Payı", Tutar = 2800m, IslemTuru = "Gider", Periyot = "Aylik", IslemGunu = 23, SonIslenmeTarihi = new DateTime(2026, 11, 23), AktifMi = true, Durum = 1, KategoriId = 10, KullaniciId = 1 },
                new TekrarEdenIslem { Id = 3, Baslik = "Dijital Abonelikler", Tutar = 240m, IslemTuru = "Gider", Periyot = "Aylik", IslemGunu = 25, SonIslenmeTarihi = new DateTime(2026, 11, 25), AktifMi = true, Durum = 1, KategoriId = 10, KullaniciId = 1 }
            );

            modelBuilder.Entity<FinansHedef>().HasData(
                new FinansHedef { Id = 1, Baslik = "Yeni Kulaklık", HedefTutar = 4500m, BirikenTutar = 1800m, HedefTarih = baseDate.Date.AddDays(45), Durum = 1, KullaniciId = 1 },
                new FinansHedef { Id = 2, Baslik = "Acil Durum Fonu", HedefTutar = 10000m, BirikenTutar = 4200m, HedefTarih = baseDate.Date.AddDays(120), Durum = 1, KullaniciId = 1 },
                new FinansHedef { Id = 3, Baslik = "Mekanik Klavye", HedefTutar = 3200m, BirikenTutar = 950m, HedefTarih = baseDate.Date.AddDays(60), Durum = 1, KullaniciId = 2 }
            );

            modelBuilder.Entity<GelenKutusuKaydi>().HasData(
                new GelenKutusuKaydi { Id = 1, Icerik = "Final projesi için veritabanı ER diyagramını temiz çiz", OlusturmaTarihi = baseDate.AddHours(-2), IslendiMi = false, Durum = 1, KullaniciId = 1 },
                new GelenKutusuKaydi { Id = 2, Icerik = "Hafta sonu okunacak makale: Minimalist arayüzlerde tipografi", OlusturmaTarihi = baseDate.AddHours(-1), IslendiMi = false, Durum = 1, KullaniciId = 1 },
                new GelenKutusuKaydi { Id = 3, Icerik = "Kütüphane kitap süresini uzat", OlusturmaTarihi = baseDate.AddHours(-1), IslendiMi = false, Durum = 1, KullaniciId = 2 }
            );

            modelBuilder.Entity<OnemliGun>().HasData(
                new OnemliGun { Id = 1, Baslik = "Web Programlama Teslimi", HedefTarih = baseDate.Date.AddDays(12), Aciklama = "Final proje sunumu ve rapor teslimi", SabitlendiMi = true, Durum = 1, KullaniciId = 1 },
                new OnemliGun { Id = 2, Baslik = "Dönem Sonu Sınavları", HedefTarih = baseDate.Date.AddDays(24), Aciklama = "Sınav haftası başlangıcı", SabitlendiMi = true, Durum = 1, KullaniciId = 1 },
                new OnemliGun { Id = 3, Baslik = "Staj Başvuru Son Günü", HedefTarih = baseDate.Date.AddDays(15), Aciklama = "CV ve portfolyo güncellemesi", SabitlendiMi = true, Durum = 1, KullaniciId = 2 }
            );

            // V4 Seed Data
            modelBuilder.Entity<AltGorev>().HasData(
                new AltGorev { Id = 1, Baslik = "Mimari diyagramı slayt 3'e ekle", TamamlandiMi = true, Sira = 1, GorevId = 1 },
                new AltGorev { Id = 2, Baslik = "Canlı demo akışını 1 kez prova et", TamamlandiMi = false, Sira = 2, GorevId = 1 },
                new AltGorev { Id = 3, Baslik = "Sonuç ve soru-cevap slaytını düzenle", TamamlandiMi = false, Sira = 3, GorevId = 1 },
                new AltGorev { Id = 4, Baslik = "EF Core migration komutlarını özetle", TamamlandiMi = true, Sira = 1, GorevId = 2 },
                new AltGorev { Id = 5, Baslik = "SQL Server yedekleme adımlarını not al", TamamlandiMi = false, Sira = 2, GorevId = 2 }
            );

            modelBuilder.Entity<Bildirim>().HasData(
                new Bildirim { Id = 1, Baslik = "Mizan Bildirim Merkezi Hazır", Mesaj = "Görev hatırlatmaları, bütçe uyarıları ve yaklaşan sabit ödemelerin burada görünecek.", Tur = "Sistem", OkunduMu = false, OlusturmaTarihi = baseDate, IlgiliUrl = "/Ajanda/Index", KullaniciId = 1 },
                new Bildirim { Id = 2, Baslik = "Mizan'a Hoş Geldin", Mesaj = "Bildirim zilinden hatırlatmalarını ve odak uyarılarını takip edebilirsin.", Tur = "Sistem", OkunduMu = false, OlusturmaTarihi = baseDate, IlgiliUrl = "/Ajanda/Index", KullaniciId = 2 }
            );

            modelBuilder.Entity<YerImi>().HasData(
                new YerImi { Id = 1, Baslik = "GitHub", Url = "https://github.com", Ikon = "💻", Sira = 1, Durum = 1, KullaniciId = 1 },
                new YerImi { Id = 2, Baslik = "Ders Notları", Url = "/Not/Index", Ikon = "📚", Sira = 2, Durum = 1, KullaniciId = 1 },
                new YerImi { Id = 3, Baslik = "Takvim", Url = "/Takvim/Index", Ikon = "🎓", Sira = 3, Durum = 1, KullaniciId = 1 },
                new YerImi { Id = 4, Baslik = "GitHub", Url = "https://github.com", Ikon = "💻", Sira = 1, Durum = 1, KullaniciId = 2 }
            );

            // V6 Seed Data: Varsayılan İlgi Alanları
            modelBuilder.Entity<IlgiAlani>().HasData(
                new IlgiAlani { Id = 1, Ad = "Yapay Zeka", AnahtarKelimeler = "yapay zeka, LLM, AI, Gemini, makine öğrenmesi", Ikon = "🤖", DilTercihi = "TR+EN", Durum = 1, KullaniciId = 1 },
                new IlgiAlani { Id = 2, Ad = "Yazılım & .NET", AnahtarKelimeler = ".NET, C#, ASP.NET Core, yazılım geliştirme, GitHub", Ikon = "💻", DilTercihi = "TR+EN", Durum = 1, KullaniciId = 1 },
                new IlgiAlani { Id = 3, Ad = "Finans & Ekonomi", AnahtarKelimeler = "ekonomi, faiz, merkez bankası, borsa, enflasyon", Ikon = "💹", DilTercihi = "TR", Durum = 1, KullaniciId = 1 },
                new IlgiAlani { Id = 4, Ad = "Dünya Gündemi", AnahtarKelimeler = "dünya gündemi, küresel ekonomi, teknoloji haberleri", Ikon = "🌍", DilTercihi = "TR+EN", Durum = 1, KullaniciId = 1 },
                new IlgiAlani { Id = 5, Ad = "Sertifika & Bootcamp", AnahtarKelimeler = "ücretsiz sertifika, bootcamp, burs, free certification, scholarship", Ikon = "🎓", DilTercihi = "TR+EN", Durum = 1, KullaniciId = 1 },
                new IlgiAlani { Id = 6, Ad = "Yapay Zeka", AnahtarKelimeler = "yapay zeka, LLM, AI, Gemini, makine öğrenmesi", Ikon = "🤖", DilTercihi = "TR+EN", Durum = 1, KullaniciId = 2 },
                new IlgiAlani { Id = 7, Ad = "Yazılım & .NET", AnahtarKelimeler = ".NET, C#, ASP.NET Core, yazılım geliştirme, GitHub", Ikon = "💻", DilTercihi = "TR+EN", Durum = 1, KullaniciId = 2 },
                new IlgiAlani { Id = 8, Ad = "Finans & Ekonomi", AnahtarKelimeler = "ekonomi, faiz, merkez bankası, borsa, enflasyon", Ikon = "💹", DilTercihi = "TR", Durum = 1, KullaniciId = 2 },
                new IlgiAlani { Id = 9, Ad = "Dünya Gündemi", AnahtarKelimeler = "dünya gündemi, küresel ekonomi, teknoloji haberleri", Ikon = "🌍", DilTercihi = "TR+EN", Durum = 1, KullaniciId = 2 },
                new IlgiAlani { Id = 10, Ad = "Sertifika & Bootcamp", AnahtarKelimeler = "ücretsiz sertifika, bootcamp, burs, free certification, scholarship", Ikon = "🎓", DilTercihi = "TR+EN", Durum = 1, KullaniciId = 2 }
            );
        }
    }
}
