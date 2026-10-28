using KontaktParser.Models;
using KontaktParser.Persistence;

namespace KontaktParser.Services;

public class ScraperService
{
    private readonly KontaktScraperApi _scraperApi;
    private readonly IProductRepository _productRepository;
    private readonly ILogger<ScraperBackgroundService> _logger;

    public ScraperService(KontaktScraperApi scraperApi, IProductRepository productRepository, ILogger<ScraperBackgroundService> logger)
    {
        _scraperApi = scraperApi;
        _productRepository = productRepository;
        _logger = logger;
    }

    public async Task ScrapAsync(CancellationToken cancellationToken = default)
    {
        foreach (var category in Enum.GetValues<ProductCategory>())
        {
            var products = await _scraperApi.ScrapAsync(category, cancellationToken);

            await SaveAsync(products, cancellationToken);
        }
    }

    private async Task SaveAsync(IEnumerable<Product> products, CancellationToken cancellationToken)
    {
        try
        {
            var count = await _productRepository.SaveProductsAsync(products, cancellationToken);
            _logger.LogInformation("Batch of {Count} products saved/updated efficiently.", count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while saving products to the database.");
        }
    }
}
