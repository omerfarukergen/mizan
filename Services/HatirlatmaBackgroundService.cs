using System.Globalization;
using System.Net;
using Microsoft.EntityFrameworkCore;
using Mizan.Data;

namespace Mizan.Services
{
    public class HatirlatmaBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<HatirlatmaBackgroundService> _logger;

        public HatirlatmaBackgroundService(
            IServiceScopeFactory scopeFactory,
            ILogger<HatirlatmaBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Mizan Hatırlatma Arka Plan Servisi başlatıldı.");

            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(60));

            // İlk kontrolü kısa bir gecikmeyle hemen yap, sonra her 60 saniyede bir tekrarla
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                await HatirlatmalariKontrolEtAsync(stoppingToken);

                while (await timer.WaitForNextTickAsync(stoppingToken))
                {
                    await HatirlatmalariKontrolEtAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Mizan Hatırlatma Arka Plan Servisi durduruldu.");
            }
        }

        private async Task HatirlatmalariKontrolEtAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<MizanDbContext>();
                var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
                var tekrarService = scope.ServiceProvider.GetRequiredService<ITekrarEdenIslemService>();

                // Günü gelen tekrar eden işlemleri otomatik kontrol et
                await tekrarService.GünüGelenleriIsleAsync(null, cancellationToken);

                var simdi = DateTime.Now;
                var bekleyenler = await db.Gorevler
                    .Include(g => g.Kullanici)
                    .Where(g => g.Durum == 1
                        && !g.TamamlandiMi
                        && !g.MailGonderildiMi
                        && g.HatirlatmaZamani != null
                        && g.HatirlatmaZamani <= simdi)
                    .ToListAsync(cancellationToken);

                if (bekleyenler.Count == 0)
                    return;

                var tr = new CultureInfo("tr-TR");

                foreach (var gorev in bekleyenler)
                {
                    var kullaniciEmail = gorev.Kullanici?.Email;
                    if (string.IsNullOrWhiteSpace(kullaniciEmail))
                    {
                        _logger.LogInformation(
                            "Görev #{GorevId} için hatırlatma zamanı geldi ancak kullanıcının e-posta adresi tanımlı değil.",
                            gorev.Id);
                        gorev.MailGonderildiMi = true;
                        continue;
                    }

                    var adSoyad = WebUtility.HtmlEncode(gorev.Kullanici?.AdSoyad ?? gorev.Kullanici?.KullaniciAdi ?? "Kullanıcı");
                    var baslik = WebUtility.HtmlEncode(gorev.Baslik);
                    var aciklama = string.IsNullOrWhiteSpace(gorev.Aciklama)
                        ? "Açıklama eklenmemiş."
                        : WebUtility.HtmlEncode(gorev.Aciklama);
                    var sonTarihMetni = gorev.SonTarih.HasValue
                        ? gorev.SonTarih.Value.ToString("dd MMMM yyyy", tr)
                        : "Belirtilmedi";

                    var htmlBody = $@"
<div style=""background:#121214;color:#f4f4f5;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',sans-serif;padding:32px;border-radius:12px;max-width:520px;margin:0 auto;border:1px solid #27272a;"">
  <div style=""font-size:13px;color:#a1a1aa;letter-spacing:0.06em;text-transform:uppercase;margin-bottom:8px;"">Mizan Hatırlatıcı</div>
  <h2 style=""margin:0 0 12px;font-size:20px;font-weight:600;color:#f4f4f5;"">{baslik}</h2>
  <p style=""margin:0 0 18px;font-size:14px;color:#a1a1aa;line-height:1.6;"">Merhaba {adSoyad}, planladığın görevin hatırlatma zamanı geldi.</p>
  <div style=""background:#1c1c20;border:1px solid #2e2e33;border-radius:10px;padding:16px;margin-bottom:18px;"">
    <div style=""font-size:13.5px;color:#f4f4f5;margin-bottom:8px;"">{aciklama}</div>
    <div style=""font-size:12.5px;color:#71717a;"">Son Tarih: <strong style=""color:#fbbf24;"">{sonTarihMetni}</strong> · Öncelik: {gorev.Oncelik}</div>
  </div>
  <div style=""font-size:12px;color:#71717a;"">Sadece 15 dakikalık küçük bir adımla başlayabilirsin — Mizan.</div>
</div>";

                    var basarili = await emailService.SendEmailAsync(
                        kullaniciEmail,
                        $"Mizan Hatırlatma: {gorev.Baslik}",
                        htmlBody,
                        cancellationToken);

                    if (basarili)
                    {
                        gorev.MailGonderildiMi = true;
                    }
                }

                await db.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Hatırlatma kontrolü sırasında beklenmeyen bir hata oluştu.");
            }
        }
    }
}
