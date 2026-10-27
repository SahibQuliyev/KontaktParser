using KontaktParser.Models;
using KontaktParser.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace KontaktParser.Services;

public class ScraperBackgroundService : BackgroundService
{
    private readonly ILogger<ScraperBackgroundService> _logger;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly KontaktScraperApi _scraperApi;


    public ScraperBackgroundService(
        ILogger<ScraperBackgroundService> logger,
        IServiceScopeFactory scopeFactory,
        KontaktScraperApi scraperApi)
    {
        _logger = logger;
        _scopeFactory = scopeFactory;
        _scraperApi = scraperApi;
    }

    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        foreach (var category in Enum.GetValues<ProductCategory>())
        {
            var products = await _scraperApi.ScrapAsync(category, cancellationToken);

            await SaveAsync(products, cancellationToken);
        }
    }

    private async Task SaveAsync(IEnumerable<Product> products, CancellationToken cancellationToken)
    {
        var scope = _scopeFactory.CreateScope();
        var productService = scope.ServiceProvider.GetRequiredService<IProductRepository>();

        try
        {
            var count = await productService.SaveProductsAsync(products, cancellationToken);
            _logger.LogInformation("Batch of {Count} products saved/updated efficiently.", count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while saving products to the database.");
        }
    }
}
