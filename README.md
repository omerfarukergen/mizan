# Mizan — Kişisel Ajanda, Not, Finans & Odak Asistanı

**Mizan**, dikkat dağınıklığını azaltmak için Apple macOS ve Notion estetiğinden ilham alan mat koyu titanyum arayüzle geliştirilmiş; günlük görev, not, gelir/gider, alışkanlık, takvim ve odak yönetimini tek çatı altında toplayan bir **ASP.NET Core MVC** web uygulamasıdır.

---

## Öne Çıkan Özellikler

### Günlük Akış & Odak
- **Bugün Ekranı & Spotlight Asistanı:** Doğal dilde tek satırda kayıt alma (ör. `"Kahve 140 TL, burs yattı 3000 TL, yarın sunumu bitir"` veya odak desteği). Arayüz tabanlı `IAsistanService` mimarisi sayesinde tek satırda harici yapay zeka API'sine (ör. Gemini API) geçirilebilir.
- **Kalıcı Odak Zamanlayıcı & Zen Modu:** Tüm sayfalardan erişilebilen sağ üst zamanlayıcı (`Pomodoro 25/5`, `Özel Geri Sayım`, `Kronometre`) ve tam ekran **Zen Odak Modu** (harici dosya gerektirmeyen Web Audio API yağmur/ortam sesi + bitiş zili). `localStorage` desteği ile sayfa değişimlerinde süreyi kaybetmez; görev satırlarındaki `▶` butonuyla doğrudan ilgili göreve bağlı başlatılabilir.
- **Gündüz / Gece Teması & Bildirim Zili:** Mat Koyu Titanyum ↔ Sıcak Kağıt (Parchment) parlamasız tema geçişi, uygulama içi bildirim zili (hatırlatmalar, yaklaşan sabit ödemeler, %80+ bütçe uyarıları) ve masaüstü Notification API desteği.
- **Hızlı Linkler (Yer İmleri):** Bugün ekranında tek tıkla erişilen sabit yer imleri bloğu.
- **Gelen Kutusu (Inbox):** Aklına geleni kategori/tarih düşünmeden anında kaydetme ve tek tıkla Görev veya Nota dönüştürme.
- **Günü Kapat & Önemli Gün Geri Sayımı:** Gün sonunda tamamlanmayan görevleri yarına aktarma, gün modu/notu kaydetme ve yaklaşan teslim tarihleri için geri sayım şeridi.
- **Hızlı Komut Paleti (`Ctrl + K` / `⌘K`):** Notlar, görevler ve finans kayıtlarında anlık arama + klavye kontrollü hızlı eylemler.

### Notlar, Görevler, Alışkanlıklar & Takvim
- **Notion Tarzı Notlar & Şablonlar:** Tek sütunlu sade belge düzenleyici, sabitleme, şerit kapak görseli, çoklu görsel galerisi (lightbox önizleme), 3 tek tıkla şablon (`Ders Notu`, `Proje Planı`, `Haftalık Değerlendirme`), nota bağlı görevler ve **Markdown (`.md`) dışa aktarma**.
- **Görevler, Alt Görevler & Eisenhower Matrisi:** `Liste | Matris` görünüm geçişi, AJAX alt görevler (`Subtasks`) + ilerleme göstergesi, Not ↔ Görev bağlantısı ve arka plan servisi (`HatirlatmaBackgroundService`) ile otomatik HTML e-posta + uygulama içi bildirim.
- **Alışkanlık Takibi:** Bugün ekranında tek tıkla işaretlenebilen yatay haplar, 14 günlük zincir matrisi ve güncel seri (streak) hesabı.
- **Aylık Takvim:** Görevler, finans hareketleri, notlar, odak süreleri, planlı sabit işlemler ve önemli günler tek takvimde; güne tıklayınca sağdan açılan detay panelinden doğrudan yeni görev ekleme.

### Finans Yönetimi
- **Gelir & Gider Takibi & Görsel Analitik:** Aylık Gelir, Gider ve Net Bakiye kartları, Sembol Seçici (Icon Picker), Chart.js **Halka Grafik (Donut Chart)** + geçen aya göre kıyaslamalı kategori dağılım tablosu, tek tıkla **Sık Harcamalar** şeridi, **Sıfır Harcama Günü** ısı haritası, fiş görseli yükleme ve UTF-8 BOM destekli **CSV dışa aktarma**.
- **Tekrar Eden Sabit İşlemler:** Kira, burs, abonelik gibi aylık/haftalık/yıllık işlemlerin günü geldiğinde mükerrer korumalı olarak otomatik işlenmesi ve net harcanabilir tutar hesabı.
- **Aylık Bütçe Limitleri & Kumbara Hedefleri:** Kategori bazlı harcama limitleri (%80 kehribar, %100 kırmızı uyarı) ve birikim hedeflerine AJAX ile hızlı `+ Para Ekle`.

### Raporlama, Çöp Kutusu & Yetkilendirme
- **Haftalık Mizan Özeti & Kişisel İçgörüler:** Gerçek SQL verilerinden hesaplanan **Mizan İçgörüsü** kartı (en verimli odak saat aralığı, en çok harcama yapılan gün, baskın gün sonu modu) ve son 7 günün görev, odak, alışkanlık ve harcama dağılımı.
- **Çöp Kutusu:** Silinen not, görev ve finans kayıtlarını geri yükleme veya ilişkili görselleriyle birlikte kalıcı silme.
- **Cookie Authentication & Rol Bazlı Yetkilendirme:** `Admin` ve `User` rolleri; Kategori ve Kullanıcı yönetimi yalnızca `Admin` rolüne açıktır.

---

## Teknoloji Yığını

- **Backend:** ASP.NET Core MVC (.NET 10 LTS), Entity Framework Core (Code First)
- **Veritabanı:** Microsoft SQL Server (`SQLEXPRESS` / LocalDB)
- **E-Posta & Arka Plan Görevleri:** `BackgroundService`, `MailKit` (SMTP) ve Resend HTTP API
- **Frontend:** Razor Views, ViewComponents, Vanilla JS (AJAX & `localStorage`), saf CSS (Mat Koyu Titanyum tasarım sistemi)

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

### 3. Veritabanını Oluşturun
**CLI:**
```bash
dotnet ef database update
```
**Visual Studio Package Manager Console:**
```powershell
Update-Database
```

### 4. Uygulamayı Başlatın
```bash
dotnet run
```

---

## E-Posta Hatırlatma Ayarları (Opsiyonel)

Hatırlatma e-postaları için proje kökünde `appsettings.Development.json` dosyası oluşturup **Resend API** anahtarınızı (veya MailKit SMTP bilgilerinizi) ekleyebilirsiniz. Bu ayarlar boş bırakılırsa uygulama hata vermez, hatırlatmaları konsola simüle ederek çalışmaya devam eder.

```json
{
  "EmailSettings": {
    "SenderEmail": "ornek@gmail.com",
    "ResendApiKey": "re_xxxxxxxxx"
  }
}
```

---

## Demo Giriş Bilgileri

Veritabanı oluşturulduğunda örnek verilerle birlikte aşağıdaki iki hesap otomatik eklenir:

| Rol | Kullanıcı Adı | Parola |
| :--- | :--- | :--- |
| **Admin** | `admin` | `1234` |
| **User** | `kullanici` | `1234` |
