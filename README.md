# Mizan

Görev, not, finans, alışkanlık, takvim ve odak takibini tek yerde toplayan, Türkçe bir kişisel ajanda uygulaması. İstersen Google Gemini ile doğal dilde kayıt ekler, ilgi alanlarına göre haber ve fırsat bülteni hazırlar.

**ASP.NET Core MVC (.NET 10)** · **Entity Framework Core 10** · **SQL Server** · **Vanilla JS**

## İçindekiler

- [Hızlı başlangıç](#hızlı-başlangıç)
- [Özellikler](#özellikler)
- [Klavye kısayolları](#klavye-kısayolları)
- [Yapay zeka ve e-posta ayarları](#yapay-zeka-ve-e-posta-ayarları)
- [Güvenlik](#güvenlik)
- [Yayına alma](#yayına-alma)
- [Testler](#testler)
- [Proje yapısı](#proje-yapısı)

## Hızlı başlangıç

**Gerekenler:** [.NET 10 SDK](https://dotnet.microsoft.com/download) ve SQL Server (Express yeterli).

1. Projeyi indir:

   ```bash
   git clone https://github.com/omerfarukergen/mizan.git
   cd mizan
   ```

2. `appsettings.json` içindeki bağlantıyı kontrol et. Varsayılan ayar bilgisayarındaki `SQLEXPRESS` örneğine bağlanır; seninki farklıysa `Server` kısmını değiştir:

   ```json
   "ConnectionStrings": {
     "MizanDb": "Server=.\\SQLEXPRESS;Database=MizanDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
   }
   ```

3. Veritabanını oluştur:

   ```bash
   dotnet tool install --global dotnet-ef
   dotnet ef database update
   ```

   İlk komut yalnızca bir kez gerekir. Visual Studio kullanıyorsan Package Manager Console'da `Update-Database` da aynı işi görür.

4. Uygulamayı başlat ve <http://localhost:5165> adresini aç:

   ```bash
   dotnet run
   ```

5. Hazır hesaplardan biriyle giriş yap:

   | Rol | Kullanıcı adı | Parola |
   | :--- | :--- | :--- |
   | Yönetici | `admin` | `1234` |
   | Kullanıcı | `kullanici` | `1234` |

   İlk girişte en az 8 karakterlik yeni bir parola belirlemen istenir. Hatırlatma ve bülten almak için Hesap sayfasından gerçek e-posta adresini de yaz.

> **Projeyi güncellediğinde** `dotnet ef database update` komutunu yeniden çalıştır. Yeni bir tablo geldiyse ilgili sayfalar bu adım olmadan açılmaz.

## Özellikler

### Bugün ve asistan

- **Bugün:** Üstte iki haftalık gün şeridi, altında seçtiğin günün işleri ve kayıtları. Gecikenler, alışkanlıkların son yedi günü, gelecek gelire kadar günlük pay ve yaklaşan ödemelerle önemli günler aynı ekranda durur.
- **Günlük pay:** Eldeki paradan, bir sonraki düzenli gelirine kadarki sabit ödemeler düşülür ve kalan günlere bölünür.
- **Doğal dille kayıt:** Tek cümleden birden fazla kayıt çıkarır, kaydetmeden önce düzenlemene izin verir.
  - *"dün kahve 165 TL, cuma sabahı sunum provası ekle"*
  - *"her ayın 5'i 12000 kira"*
- **Doğal dille soru:** *"Bu ay yeme-içmeye ne kadar harcadım?"* gibi soruların yanıtındaki rakamlar doğrudan veritabanından gelir, yapay zeka tarafından üretilmez.
- **Gelen kutusu ve Günü Kapat:** Aklına geleni hızlıca yaz, sonra göreve veya nota çevir. Gün sonunda kalan görevleri ertesi güne aktar.

### Görevler, notlar ve takvim

- **Görevler:** Liste veya Eisenhower matrisi görünümü, alt görevler, öncelik ve e-posta hatırlatması.
- **Notlar:** Canlı Markdown önizleme, otomatik kayıt, şablonlar, kapak ve görsel galerisi, `.md` olarak indirme.
- **Alışkanlıklar:** Son dört haftanın takvimi, arka arkaya yapılan günlerin zinciri, seri ve hedef takibi.
- **Takvim:** Ay görünümü ve seçtiğin günün işleri, harcamaları, notları, odak süresi, sabit ödemeleri ve önemli günleri yan yana.
- **Haftalık özet:** Son 7 günün işleri, odağı, alışkanlıkları ve harcaması; odak ve harcama önceki 7 günle karşılaştırılır.
- **Çöp kutusu:** Silinen kayıtları geri yükleme veya kalıcı olarak silme.

### Para

- Gelir ve gider kaydı, fiş görseli, kendi simgeli ve renkli kategorilerin.
- Kategori dağılımı, son 6 ayın gelir-gider grafiği, en büyük harcamalar ve sıfır harcama günleri.
- Kendini tekrar eden işlemler (kira, abonelik, maaş), kullanıcıya özel aylık bütçe limitleri ve kumbara hedefleri.
- Sayfadan ayrılmadan kullanılan hesap makinesi ve Excel'de açılabilen CSV dışa aktarma.

### Radar

- İlgi alanlarına göre Google Haberler ve RSS/Atom kaynaklarını tarar; haberleri Türkçe özetler, 1-10 arası puanlar ve varsa son başvuru tarihini bulur. Gemini anahtarı yoksa haberler çevrilmeden, yerel puanlamayla listelenir.
- Sabah, öğle ve akşam bültenlerini seçtiğin saatte e-postayla gönderir, kritik fırsatları ayrıca bildirir.
- Bir haberi kaydeder, göreve veya nota çevirir ya da linklerine ekler.
- Okunmuş ve kaydedilmemiş eski haberleri 30 gün sonra temizler.

### Odak

- Pomodoro (25/5), özel geri sayım ve kronometre. Süre, sayfa değiştirsen de devam eder.
- Ortam sesli, tam ekran **Zen modu**.

## Klavye kısayolları

| Kısayol | Ne yapar |
| :--- | :--- |
| `Ctrl` + `K` | Arama, kayıtlı linkler ve hızlı ekleme |
| `Ctrl` + `S` | Açık notu hemen kaydet |
| `B` | Tutarları gizle / göster |
| `Z` | Zen modu |
| `C` | Hesap makinesi (Para sayfasında) |
| `?` | Kısayol rehberi |
| `Esc` | Açık pencereyi kapat |

## Yapay zeka ve e-posta ayarları

İkisi de isteğe bağlıdır. Anahtar girmezsen asistan ve Radar yerel modda çalışır, e-postalar gönderilmez ve yalnızca konsola yazılır.

```bash
dotnet user-secrets set "GeminiSettings:ApiKey" "GEMINI_ANAHTARIN"
dotnet user-secrets set "EmailSettings:ResendApiKey" "RESEND_ANAHTARIN"
```

Gmail ile göndermek istersen Resend yerine şunları ayarla:

```bash
dotnet user-secrets set "EmailSettings:SenderEmail" "adresin@gmail.com"
dotnet user-secrets set "EmailSettings:AppPassword" "GMAIL_UYGULAMA_PAROLASI"
```

**Bilmen iyi olur:**

- Anahtarları `appsettings.json` dosyasına yazma, bu dosya GitHub'a gider. `dotnet user-secrets` veya git'in yok saydığı `appsettings.Development.json` kullan.
- Gemini anahtarı girdiğinde şunlar işlenmek üzere Google'a gönderilir: asistana yazdığın cümleler, kategori adların, ilgi alanların ve taranan haberlerin başlık ve özetleri. Harcama ve görev kayıtların toplu olarak gönderilmez.
- Uygulama açıkken Radar arka planda çalışır: ilk kontrol açılıştan 45 saniye sonra yapılır. E-posta anahtarın varsa bülten gönderebilir.

## Güvenlik

- **Parolalar** PBKDF2 ile hash'lenir. En kısa parola 8 karakterdir.
- **Giriş sınırı:** Aynı adresten bir hesaba 5, toplamda 20 denemeden sonra giriş 5 dakikaya kadar kapanır.
- **Oturum:** Pasife alınan veya rolü değişen kullanıcının oturumu bir sonraki istekte düşer.
- **Formlar:** Yalnızca izin verilen alanlar okunur, kayıtların kullanıcıya ait olduğu kontrol edilir ve tüm gönderimler CSRF'ye karşı korunur.
- **Dosya yükleme:** Uzantı ve boyutun yanında dosyanın gerçekten görsel olup olmadığına bakılır.
- **Yedek:** Hesap sayfasından kayıtlarını JSON olarak indirebilirsin. Parola ve yüklediğin görsel dosyaları bu yedekte yer almaz.

## Yayına alma

1. Varsayılan `1234` parolalarını **önce geliştirme ortamında** değiştir. Yayında (`Production`) bu parolayla giriş kapalıdır.
2. Sunucudaki veritabanında `dotnet ef database update` çalıştır.
3. Bağlantı dizesini ve anahtarları ortam değişkeni olarak ver, örneğin `ConnectionStrings__MizanDb` ve `GeminiSettings__ApiKey`.
4. Uygulama bir ters proxy (Nginx, Cloudflare vb.) arkasındaysa gerçek ziyaretçi adresinin iletilmesini ayarla. Yoksa giriş sınırı tüm ziyaretçileri tek adres sayar.

## Testler

```bash
dotnet test tests/Mizan.Tests
```

Testler bellek içi veritabanı kullanır; SQL Server, e-posta veya Gemini anahtarı gerektirmez. Uygulama açıksa önce kapat, yoksa dosya kilitli olduğu için derleme hata verir.

## Proje yapısı

```text
mizan/
├── Controllers/       # Sayfalar ve AJAX uçları
├── Services/          # Finans, asistan, Radar, e-posta ve arka plan servisleri
├── Models/            # Veritabanı tabloları, ayarlar ve ViewModels
├── Data/              # MizanDbContext, başlangıç verileri, sahiplik kontrolleri
├── Migrations/        # Veritabanı sürümleri
├── ViewComponents/    # Günün özeti ve gelen kutusu rozeti
├── Views/             # Razor sayfaları
├── wwwroot/           # CSS, JavaScript ve yüklenen görseller
└── tests/Mizan.Tests/ # xUnit testleri
```

**Kullanılan başlıca kütüphaneler:** Entity Framework Core, MailKit, xUnit.
