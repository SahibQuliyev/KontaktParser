using KontaktParser.Models;
using KontaktParser.Options;
using KontaktParser.Persistence;
using Microsoft.Extensions.Options;

namespace KontaktParser.Services;

public class ScraperBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ScraperBackgroundService> _logger;
    private readonly TimeSpan _period;

    public ScraperBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<ScraperBackgroundService> logger,
        IOptions<BackgroundServiceSettings> backgroundServiceSettings)
    {
        _logger = logger;
        _period = TimeSpan.FromMinutes(backgroundServiceSettings.Value.PeriodInMinutes);
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Background scraper started.");

        using var timer = new PeriodicTimer(_period);

        while (!stoppingToken.IsCancellationRequested &&
               await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var scraperService = scope.ServiceProvider.GetRequiredService<ScraperService>();
                await scraperService.ScrapAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred during scraping.");
            }
        }
    }
}
