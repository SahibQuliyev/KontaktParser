namespace KontaktParser.Services;

using Microsoft.Playwright;
using KontaktParser.Models;
using Microsoft.Extensions.Logging;

public class PlaywrightScraperService : IScraperService
{
    private readonly ILogger<PlaywrightScraperService> _logger;

    public PlaywrightScraperService(ILogger<PlaywrightScraperService> logger)
    {
        _logger = logger;
    }

    public async Task<IEnumerable<Product>> ScrapeCategoryAsync(string categoryUrl, int maxPages = 0, CancellationToken cancellationToken = default)
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = false });

        var context = await browser.NewContextAsync();

        var page = await context.NewPageAsync();

        await page.AddInitScriptAsync(@"
            Object.defineProperty(navigator, 'webdriver', {
                get: () => false
            });
        ");

        if (maxPages == 0)
        {
            maxPages = await FindMaxPage(categoryUrl, page);
            _logger.LogInformation("Detected max pages: {MaxPages}", maxPages);
        }

        var products = new List<Product>();

        var baseUrl = categoryUrl.Split('?')[0];

        for (var pageNumber = 1; pageNumber <= maxPages; pageNumber++)
        {
            var targetUrl = $"{baseUrl}?p={pageNumber}";
            _logger.LogInformation("Scraping page {Page}: {Url}", pageNumber, targetUrl);

            try
            {
                await page.GotoAsync(targetUrl, new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 30000 });

                await page.WaitForSelectorAsync("div.product-grid", new PageWaitForSelectorOptions { Timeout = 10000 });

                await page.WaitForSelectorAsync("div.product-grid", new PageWaitForSelectorOptions { Timeout = 10000 });
                var productCards = await page.QuerySelectorAllAsync("div.product-card");

                if (productCards.Count == 0)
                {
                    _logger.LogInformation("No products found on page {Page}. Stopping pagination.", pageNumber);
                    break;
                }

                _logger.LogInformation("Found {Count} products on page {Page}.", productCards.Count, pageNumber);

                foreach (var card in productCards)
                {
                    var titleElement = await card.QuerySelectorAsync("span.product-card__title");
                    var title = titleElement != null ? await titleElement.InnerTextAsync() : "Unknown";

                    var linkElement = await card.QuerySelectorAsync("a.product-card__name-row");
                    var relativeUrl = linkElement != null ? await linkElement.GetAttributeAsync("href") ?? string.Empty : string.Empty;

                    var priceElement = await card.QuerySelectorAsync("span.product-card__price");
                    var priceText = priceElement != null ? await priceElement.InnerTextAsync() : "0";

                    var oldPriceElement = await card.QuerySelectorAsync("span.product-card__old-price");
                    var oldPriceText = oldPriceElement != null ? await oldPriceElement.InnerTextAsync() : null;
                    var isInStock = await card.QuerySelectorAsync(".is-out-stock") == null;
                    var onlineOnly = await card.QuerySelectorAsync(".tag--blue") != null;

                    products.Add(new Product
                    {
                        Title = title.Trim(),
                        Price = ParsePrice(priceText.Trim()),
                        OldPrice = !string.IsNullOrEmpty(oldPriceText) ? ParsePrice(oldPriceText.Trim()) : null,
                        ProductUrl = relativeUrl.StartsWith("http") ? relativeUrl : $"https://kontakt.az{relativeUrl}",
                        IsInStock = isInStock,
                        OnlineOnly = onlineOnly,
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while scraping page {Page}", pageNumber);
                break;
            }
        }

        _logger.LogInformation("Successfully scraped {Count} products!", products.Count);

        return products;
    }

    private static async Task<int> FindMaxPage(string categoryUrl, IPage page)
    {
        await page.GotoAsync(categoryUrl, new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 30000 });
        var pageTags = await page.QuerySelectorAllAsync("a.pagination__item");

        var maxPage = 1;

        foreach (var tag in pageTags)
        {
            var tagText = await tag.InnerTextAsync();

            if (int.TryParse(tagText, out var pageNum))
            {
                maxPage = Math.Max(maxPage, pageNum);
            }
        }

        return maxPage;
    }

    private static decimal ParsePrice(string priceText)
    {
        if (string.IsNullOrWhiteSpace(priceText))
            return 0m;

        var cleanString = new string([.. priceText.Where(c => char.IsDigit(c) || c == '.' || c == ',')]);

        if (decimal.TryParse(cleanString.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var result))
        {
            return result;
        }

        return 0m;
    }
}
