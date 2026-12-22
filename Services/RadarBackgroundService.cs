namespace Mizan.Services
{
    /// <summary>
    /// Uygulama açılış hızını etkilemeden 45 saniye sonra başlayan ve her 15 dakikada bir
    /// Mizan Radar bülten saati ile periyodik tarama/kritik fırsat akışını kontrol eden arka plan servisi.
    /// </summary>
    public class RadarBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<RadarBackgroundService> _logger;
        private DateTime? _sonTemizlikTarihi;

        public RadarBackgroundService(
            IServiceScopeFactory scopeFactory,
            ILogger<RadarBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                // İlk açılışta uygulamanın hemen hazır olması için 45 sn bekle
                await Task.Delay(TimeSpan.FromSeconds(45), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            await KontrolCalistirAsync(stoppingToken);

            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15));
            while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
            {
                await KontrolCalistirAsync(stoppingToken);
            }
        }

        private async Task KontrolCalistirAsync(CancellationToken stoppingToken)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var koordinator = scope.ServiceProvider.GetRequiredService<RadarTaramaKoordinatorService>();
                await koordinator.ArkaPlanKontroluYapAsync(stoppingToken);

                // Günde 1 kez (ilk açılışta ve sonrasında 24 saatte bir) 30 günden eski okunmuş öğeleri temizle
                var simdi = DateTime.Now;
                if (_sonTemizlikTarihi == null || (simdi - _sonTemizlikTarihi.Value) >= TimeSpan.FromHours(24))
                {
                    await koordinator.EskiOkunmusOgeleriTemizleAsync(stoppingToken);
                    _sonTemizlikTarihi = simdi;
                }
            }
            catch (OperationCanceledException)
            {
                // Normal kapanış
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "RadarBackgroundService periyodik kontrolünde hata oluştu.");
            }
        }
    }
}
