# Mizan — Kişisel Ajanda, Not, Finans, Odak & Radar Asistanı

**Mizan**, dikkat dağınıklığını azaltmak için Apple macOS ve Notion estetiğinden ilham alan (**Gece: Mat Koyu Titanyum** / **Gündüz: Sıcak Kağıt**) arayüzle geliştirilmiş; günlük görev, Markdown not, finans + hesap makinesi, alışkanlık, takvim, odak zamanlayıcı, doğal dil Gemini AI asistanı ve kişisel haber/fırsat radarını tek çatı altında toplayan bir **ASP.NET Core MVC** web uygulamasıdır.

---

## Öne Çıkan Özellikler

### Genel Panel, Günlük Akış & Yapay Zeka Asistanı
- **Bento Grid Genel Panel:** Saate göre selamlama, 4 canlı KPI kartı (Görevler, Bu Ay Net Bakiye, Günlük Odak Süresi, Alışkanlık Serisi), alışkanlık hapları, aktif görevler, mini nakit akışı, yaklaşan sabit ödemeler, geri sayımlar, **Radar'dan Öne Çıkanlar** ve hızlı linkler.
- **Gemini AI + Yerel Fallback Spotlight Asistanı (Yazma & Okuma):**
  - **Kayıt Oluşturma (Write Intent):** Doğal Türkçe tek cümleden birden fazla işlem çıkarır (ör. *"dün kahve 165 TL, cuma sabahı sunum provası ekle"*, *"yarın Ziraat Bankası'na git diye görev koy"*, *"her ayın 5'i 12000 kira"*). Görev kartlarında tarih, hatırlatma saati ve öncelik kaydetmeden önce düzenlenebilir.
  - **Akıllı Sorgulama (Read Intent):** *"Bu ay yeme-içmeye ne kadar harcadım?"*, *"Yarınki görevlerim ne?"*, *"Bu ay gelirim ve net bakiyem ne?"*, *"Son 7 gün en önemli radar haberleri ne?"* gibi soruları `IAsistanSorguService` üzerinden gerçek SQL/LINQ verileriyle yanıt kartı olarak döner (AI rakam uydurmaz, SQL üretmez).
  - API anahtarı boşsa, kota (429) veya ağ hatasında uygulama kırılmadan otomatik **Yerel Yedek Mod**'a (`YerelAsistanService`) geçer.
- **Mizan Radar (Kişisel Haber, Finans & Sertifika Radarı):**
  - RSS 2.0 + Atom XML toplayıcı (`RssToplayiciService`), SHA256 `LinkHash` ile mükerrer eleme ve kişisel ilgi dalları (TR / TR+EN dinamik Google News kaynakları).
  - Tek toplu Gemini isteğiyle Türkçe başlık, özet, kategori, 1–10 önem puanı ve son başvuru tarihi çıkarımı (hata durumunda yerel puanlayıcı fallback).
  - **Sabah / Öğle / Akşam** planlı HTML bülten slotları (90 dk pencere koruması), bekleme süreli (**cooldown**) tek birleşik kritik fırsat maili, uygulama içi bildirim ve 30 günden eski okunmuş öğeler için otomatik temizlik (**retention**).
  - Tek tıkla **Kaydet**, **Göreve Ekle**, **Nota At**, **Yer İmine At** ve **Şimdi Test Bülteni Gönder**.
- **Kalıcı Odak Zamanlayıcı & Zen Modu:** Tüm sayfalarda erişilebilen `Pomodoro (25/5)`, `Özel Geri Sayım`, `Kronometre` ve tam ekran **Zen Odak Modu** (Web Audio API ortam sesi + zil). `localStorage` ile sayfa geçişlerinde süreyi korur.
- **Gelen Kutusu (Inbox), Günü Kapat & Hızlı Komut Paleti (`Ctrl + K`):** Zihin boşaltma + tek tıkla Görev/Nota dönüştürme, gün sonu görev aktarma/mod kaydı ve klavye kontrollü anlık arama (`Ctrl + K`, `?` kısayollar rehberi, `B` bakiye gizle/göster).

### Notlar, Görevler, Alışkanlıklar & Takvim
- **Notion Tarzı Notlar, Canlı Markdown Önizleme & Otomatik Kayıt:** **Düzenle / Bölünmüş / Önizle** modları, XSS korumalı Markdown render (`javascript:` engelli, başlık, liste, `- [ ]` yapılacak kutusu, kod bloğu, alıntı, tablo, link), 2,5 sn sessiz AJAX otomatik kayıt, `Ctrl + S` anında kayıt, şablonlar, kapak & çoklu görsel galerisi ve `.md` dışa aktarma.
- **Görevler, Alt Görevler & Eisenhower Matrisi:** `Liste | Matris` geçişi, AJAX alt görevler, Not ↔ Görev bağlantısı ve optimize edilmiş `HatirlatmaBackgroundService` (60 sn görev hatırlatması, saatlik tekrar eden işlem/bütçe kontrolü).
- **Alışkanlıklar & Aylık Takvim:** 14 günlük zincir matrisi + seri hesabı; aylık takvimde görev, harcama, not, odak süresi, sabit ödemeler ve önemli günler tek ekranda.

### Finans Yönetimi
- **Modern Fintech Paneli & Yapışkan Hesap Makinesi:** Net bakiye, tasarruf oranı, sabitler sonrası kalan bütçe, **Chart.js Halka Grafik** + geçen aya göre kıyaslamalı kategori dağılım tablosu, **Son 6 Ay Gelir vs Gider Çubuk Grafiği**, **En Büyük 3 Harcama**, **Sık Harcamalar**, **Sıfır Harcama Günü** ısı haritası ve sağda sabit (mobilde çekmece) **Hesap Makinesi** (klavye destekli, `÷2/÷3/÷4` bölme, geçmiş ve doğrudan Gelir/Gider aktarım).
- **Otomatik Türkçe Emoji Eşleştirme & Kişisel Kategoriler:** Başlık yazılırken otomatik sembol önerisi, kullanıcıya özel gelir/gider kategorisi ekleme, tek tıkla tekrar eden işlem kuralı oluşturma, "Bugüne Kopyala", kullanıcıya özel aylık bütçe limitleri, kumbara hedefleri, fiş görseli yükleme ve UTF-8 BOM destekli **CSV dışa aktarma**.

### Hesap, Güvenlik & Yedekleme
- **PBKDF2 Parola Hashleme (`PasswordHasher<Kullanici>`):** Tüm yeni kayıtlar ve şifre değişiklikleri PBKDF2 ile hashlenir; eski düz metin seed hesapları ilk girişte otomatik olarak hash'e yükseltilir.
- **Giriş Koruması:** Aynı adresten bir hesaba 5, toplamda 20 denemeden sonra giriş 5 dakikalık pencere dolana kadar kapanır. Pasife alınan veya rolü değişen kullanıcının oturumu bir sonraki istekte düşer.
- **Form Alanı Kısıtlaması:** Formlardan yalnızca `[Bind]` ile izin verilen alanlar okunur; kategori ve not kimliklerinin kullanıcıya ait olduğu doğrulanır.
- **Global CSRF Koruması:** `AutoValidateAntiforgeryTokenAttribute` + `<meta name="csrf-token">` + merkezi `mizanFetch()` yardımcısı ile hem formlar hem tüm AJAX POST istekleri korunur.
- **Dosya Yükleme Magic Bytes Doğrulaması:** Profil fotoğrafı, not görseli ve fiş yüklemelerinde uzantı + boyut + gerçek dosya başlığı (`JPEG/PNG/WebP/GIF`) imzası kontrol edilir ve `Guid` dosya adı üretilir.
- **Özel Hata Sayfaları & Tek Tıkla Tam JSON Yedek:** Stack trace ifşa etmeyen `400/403/404/500` ekranları ve Profil sayfasından tüm kişisel veriyi (parola/token hariç) `mizan-yedek-yyyy-MM-dd.json` olarak indirme.
- **Bakiye Gizle/Göster, Özel Toast/Onay Modalları & Sol Menü Gruplaması:** `Akış`, `Çalışma`, `Diğer` (ve Admin için `Yönetim`) gruplu ferah menü; sıfır native `alert()`/`confirm()`.

---

## Proje Mimarisi

```text
Mizan/
├── Controllers/       # MizanBaseController + ince MVC controller'ları (Ajanda, Harcama, Radar, Not, Gorev, Account, Home...)
├── Services/          # FinansService, PanelService, GeminiAsistanService, YerelAsistanService, AsistanSorguService,
│                      # RssToplayiciService, RadarAnalizService, RadarTaramaKoordinatorService, RadarBackgroundService,
│                      # HatirlatmaBackgroundService, SmtpEmailService, TekrarEdenIslemService, DosyaDogrulamaHelper
├── Models/            # EF Core entity'leri, ayarlar (GeminiSettings, RadarSettings) ve ViewModels
├── Data/              # MizanDbContext + Seed Data
├── Migrations/        # Code-First SQL Server migration'ları (InitialCreate -> MizanV8KullaniciButceLimiti)
├── tests/             # Mizan.Tests: xUnit birim ve uçtan uca testleri (bellek içi veritabanı)
├── ViewComponents/    # GununOzetiViewComponent, InboxRozetViewComponent
├── Views/             # Razor görünümleri (_Layout, gruplu _Navbar, Panel, Radar, Finans, Notlar, Profil, Home/Error...)
└── wwwroot/
    ├── css/           # Modüler CSS: base.css, components.css, pages.css, radar.css
    └── js/            # Modüler Vanilla JS: core.js, spotlight.js, focus.js, finance.js, radar.js, tasks.js, notes.js
```

---

## Teknoloji Yığını

- **Backend:** ASP.NET Core MVC (.NET 10), Entity Framework Core 10 (Code First), yerleşik `PasswordHasher<TUser>`
- **Veritabanı:** Microsoft SQL Server (`SQLEXPRESS` / LocalDB)
- **Yapay Zeka & Veri Akışı:** Google Gemini REST API (`gemini-3.5-flash-lite` + yerel fallback), `System.Xml.Linq` RSS/Atom ayrıştırıcı
- **E-Posta & Arka Plan Servisleri:** `BackgroundService`, `MailKit` (SMTP) ve Resend HTTP API
- **Frontend:** Razor Views, ViewComponents, Modüler Vanilla JS (`mizanFetch`, `localStorage`, Web Audio API), Chart.js, Modüler CSS

---

## Kurulum ve Çalıştırma

### 1. Projeyi Klonlayın
```bash
git clone https://github.com/omerfarukergen/mizan.git
cd mizan
```

### 2. Veritabanı Bağlantısını Kontrol Edin
`appsettings.json` dosyasındaki bağlantı dizesini kendi SQL Server örneğinize göre kontrol edin (varsayılan `.\SQLEXPRESS`):
```json
"ConnectionStrings": {
  "MizanDb": "Server=.\\SQLEXPRESS;Database=MizanDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
}
```

### 3. Veritabanını Oluşturun / Güncelleyin
**.NET CLI:**
```bash
dotnet ef database update
```
**Visual Studio Package Manager Console:**
```powershell
Update-Database
```
> Projeyi güncellediğinizde yeni migration gelmiş olabilir; bu adımı her güncellemeden sonra tekrarlayın.

### 4. Uygulamayı Başlatın
```bash
dotnet run
```

### 5. Testleri Çalıştırın (Opsiyonel)
```bash
dotnet test tests/Mizan.Tests
```
Testler SQL Server, e-posta veya Gemini anahtarı gerektirmez.

---

## API & E-Posta Ayarları (Opsiyonel — User Secrets / `appsettings.Development.json`)

Hassas anahtarlar `appsettings.json` içine yazılmaz. Yerel geliştirmede **User Secrets** veya `.gitignore` içindeki `appsettings.Development.json` kullanabilirsiniz:

```bash
dotnet user-secrets set "GeminiSettings:ApiKey" "YOUR_GEMINI_API_KEY"
dotnet user-secrets set "EmailSettings:ResendApiKey" "YOUR_RESEND_API_KEY"
```

Veya proje kökünde `appsettings.Development.json` oluşturun:
```json
{
  "EmailSettings": {
    "SenderEmail": "ornek@gmail.com",
    "ResendApiKey": "re_xxxxxxxxx"
  },
  "GeminiSettings": {
    "ApiKey": "YOUR_GEMINI_API_KEY"
  }
}
```

> Bu anahtarlar boş bırakılsa dahi Mizan hata vermez; Spotlight ve Radar otomatik yerel yedek moda, e-posta gönderimleri ise konsol simülasyonuna geçer.

---

## Demo Giriş Bilgileri

| Rol | Kullanıcı Adı | Parola |
| :--- | :--- | :--- |
| **Admin** | `admin` | `1234` |
| **User** | `kullanici` | `1234` |

*Varsayılan `1234` parolası yalnızca geliştirme ortamında (`dotnet run`) çalışır ve ilk girişte en az 8 karakterlik yeni bir parola belirlenmesi istenir. Yayındaki sitede (`Production`) bu parolayla giriş kapalıdır; parolayı yayına almadan önce geliştirme ortamında değiştirin.*
