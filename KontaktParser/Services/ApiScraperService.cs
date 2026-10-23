using System.Net.Http.Json;
using KontaktParser.Models;
using Microsoft.Extensions.Logging;

namespace KontaktParser.Services;

public class ApiScraperService : IScraperService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<ApiScraperService> _logger;

    public ApiScraperService(IHttpClientFactory httpClientFactory, ILogger<ApiScraperService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<IEnumerable<ProductItem>> ScrapeCategoryAsync(string apiUrl, CancellationToken cancellationToken = default)
    {
        var client = _httpClientFactory.CreateClient("KontaktClient");

        try
        {
            _logger.LogInformation("Отправка запроса к API: {Url}", apiUrl);

            var response = await client.GetFromJsonAsync<ProductResponse>(apiUrl, cancellationToken);

            if (response?.Products == null || response.Products.Count == 0)
            {
                _logger.LogWarning("API returned an empty list of products.");
                return [];
            }

            var result = new List<ProductItem>();

            foreach (var p in response.Products)
            {
                result.Add(new ProductItem
                {
                    Title = p.Name,
                    Price = p.PriceRange?.MinimumPrice?.FinalPrice?.Value ?? 0,
                    Currency = p.PriceRange?.MinimumPrice?.FinalPrice?.Currency ?? "AZN",
                    ProductUrl = $"https://kontakt.az/{p.UrlKey}",
                    IsInStock = p.StockItem?.InStock ?? false
                });
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while requesting the API catalog.");
            throw;
        }
    }
}
