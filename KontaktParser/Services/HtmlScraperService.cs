namespace KontaktParser.Services;

using AngleSharp;
using KontaktParser.Models;
using Microsoft.Extensions.Logging;

public class HtmlScraperService : IScraperService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<HtmlScraperService> _logger;

    public HtmlScraperService(IHttpClientFactory httpClientFactory, ILogger<HtmlScraperService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<IEnumerable<ProductItem>> ScrapeCategoryAsync(string categoryUrl, CancellationToken cancellationToken = default)
    {
        var client = _httpClientFactory.CreateClient("KontaktClient");

        try
        {
            _logger.LogInformation("Sending HTTP request to category URL: {Url}", categoryUrl);

            var htmlContent = await client.GetStringAsync(categoryUrl, cancellationToken);

            // Use AngleSharp to parse the raw HTML into a DOM document
            var config = Configuration.Default;
            var context = BrowsingContext.New(config);
            var document = await context.OpenAsync(req => req.Content(htmlContent), cancellationToken);

            // TODO: Replace these placeholder CSS selectors with actual ones from Kontakt.az DOM structure
            var productCards = document.QuerySelectorAll(".product-card"); // Placeholder selector

            var products = new List<ProductItem>();

            foreach (var card in productCards)
            {
                var title = card.QuerySelector(".product-card__title")?.TextContent?.Trim() ?? string.Empty;
                var relativeUrl = card.QuerySelector("a.product-card__name-row")?.GetAttribute("href") ?? string.Empty;
                var priceText = card.QuerySelector(".product-price")?.TextContent?.Trim() ?? "0";

                products.Add(new ProductItem
                {
                    Title = title,
                    Price = ParsePrice(priceText),
                    ProductUrl = relativeUrl.StartsWith("http") ? relativeUrl : $"https://kontakt.az{relativeUrl}",
                    IsInStock = true // Will refine based on availability element later
                });
            }

            _logger.LogInformation("Successfully parsed {Count} products from HTML.", products.Count);
            return products;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while scraping the HTML category page.");
            throw;
        }
    }

    private decimal ParsePrice(string priceText)
    {
        // Simple cleaner to extract numbers from price text like "649.99 ₼"
        var cleanString = new string(priceText.Where(c => char.IsDigit(c) || c == '.' || c == ',').ToArray());
        if (decimal.TryParse(cleanString.Replace(',', '.'), out var price))
        {
            return price;
        }
        return 0m;
    }
}
