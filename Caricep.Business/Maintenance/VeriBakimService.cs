using ksp1.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ksp1.Services
{
    /// <summary>
    /// Veritabanı şişmesin diye her gece 03:30'da eski işlem geçmişi (AuditLogs) satırlarını siler.
    /// Cari, hareket ve giderlere ASLA dokunmaz.
    /// Bakim:IslemGecmisiGun ayarı yoksa ya da 0 ise hiçbir şey silmez.
    /// </summary>
    public sealed class VeriBakimService : BackgroundService
    {
        public const int EnAzGun = 90;
        private const int Parti = 2000;

        private readonly IServiceScopeFactory _scopes;
        private readonly IConfiguration _configuration;
        private readonly ILogger<VeriBakimService> _logger;

        public VeriBakimService(IServiceScopeFactory scopes, IConfiguration configuration, ILogger<VeriBakimService> logger)
        {
            _scopes = scopes;
            _configuration = configuration;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var now = DateTime.Now;
                var next = now.Date.AddHours(3.5);
                await Task.Delay((next > now ? next : next.AddDays(1)) - now, stoppingToken);

                try
                {
                    using var scope = _scopes.CreateScope();
                    var deleted = await TemizleAsync(
                        scope.ServiceProvider.GetRequiredService<Context>(),
                        _configuration.GetValue<int>("Bakim:IslemGecmisiGun"),
                        stoppingToken);
                    _logger.LogInformation("Gece bakimi bitti. Silinen eski islem gecmisi: {Count}", deleted);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Gece bakimi yapilamadi, yarin tekrar denenecek.");
                }
            }
        }

        public static async Task<int> TemizleAsync(Context context, int gun, CancellationToken cancellationToken = default)
        {
            if (gun <= 0)
            {
                return 0;
            }

            var limit = DateTime.Today.AddDays(-Math.Max(gun, EnAzGun));
            var total = 0;
            while (true)
            {
                // Küçük partiler: silme sürerken kimse beklemez.
                var count = await context.AuditLogs
                    .Where(x => x.CreatedAt < limit)
                    .OrderBy(x => x.CreatedAt)
                    .Take(Parti)
                    .ExecuteDeleteAsync(cancellationToken);
                total += count;
                if (count < Parti)
                {
                    return total;
                }

                await Task.Delay(200, cancellationToken);
            }
        }
    }
}
