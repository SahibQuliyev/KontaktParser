using KontaktParser.Helpers;
using KontaktParser.Models;
using KontaktParser.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Playwright;
using Polly;
using Polly.Retry;

namespace KontaktParser.Services;

public class KontaktScraperApi
{
    private readonly ILogger<KontaktScraperApi> _logger;
    private readonly ResiliencePipeline _pipeline;
    private readonly IOptions<ScraperSettings> _scraperSettings;
    private readonly IOptions<KontaktSettings> _kontaktSettings;


    public KontaktScraperApi(ILogger<KontaktScraperApi> logger, IOptions<ScraperSettings> scraperSettings, IOptions<KontaktSettings> kontaktSettings)
    {
        _logger = logger;
        _scraperSettings = scraperSettings;
        _kontaktSettings = kontaktSettings;

        _pipeline = new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = 3,
                Delay = TimeSpan.FromSeconds(2),
                BackoffType = DelayBackoffType.Exponential,
                ShouldHandle = new PredicateBuilder()
                    .Handle<PlaywrightException>()
                    .Handle<TimeoutException>()
            })
            .Build();
    }

    public async Task<IEnumerable<Product>> ScrapAsync(ProductCategory category, CancellationToken cancellationToken = default)
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = false });

        var context = await browser.NewContextAsync();

        var page = await context.NewPageAsync();

        var products = new List<Product>();

        var baseUrl = _kontaktSettings.Value.BaseUrl;

        var categoryName = ScrapHelper.CategotyMapper(category);
        var path = _kontaktSettings.Value.Categories[categoryName];
        var targetUrl = $"{baseUrl}/{path}";

        var maxPages = await ScrapHelper.FindMaxPage(targetUrl, page);
        _logger.LogInformation("Detected max pages: {MaxPages} for category {Category}", maxPages, categoryName);

        for (var pageNumber = 1; pageNumber <= maxPages; pageNumber++)
        {
            var pageUrl = pageNumber == 1 ? targetUrl : $"{targetUrl}?p={pageNumber}";
            _logger.LogInformation("Scraping page {Page} of category {Category}: {Url}", pageNumber, categoryName, targetUrl);

            try
            {
                await _pipeline.ExecuteAsync(async token =>
                {
                    await Task.Delay(Random.Shared.Next(_scraperSettings.Value.DelayMinMs, _scraperSettings.Value.DelayMaxMs), token);
                    await page.GotoAsync(pageUrl, new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
                }, cancellationToken);

                await page.WaitForSelectorAsync("div.product-grid", new PageWaitForSelectorOptions { Timeout = _scraperSettings.Value.TimeoutMs });

                var productCards = await page.QuerySelectorAllAsync("div.product-card");

                if (productCards.Count == 0)
                {
                    _logger.LogInformation("No products found on page {Page} of category {Category}. Stopping pagination.", pageNumber, categoryName);
                    break;
                }

                _logger.LogInformation("Found {Count} products on page {Page} of category {Category}.", productCards.Count, pageNumber, categoryName);

                foreach (var card in productCards)
                {
                    await ExtractAndAddProductAsync(products, card, category);
                }

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while scraping page {Page} of category {Category}.", pageNumber, categoryName);
            }
        }

        return products;
    }

    private static async Task ExtractAndAddProductAsync(List<Product> products, IElementHandle card, ProductCategory category)
    {
        var titleElement = await card.QuerySelectorAsync("span.product-card__title");
        var title = titleElement != null ? await titleElement.InnerTextAsync() : "Unknown";

        var linkElement = await card.QuerySelectorAsync("a.product-card__name-row");
        var relativeUrl = linkElement != null ? await linkElement.GetAttributeAsync("href") ?? string.Empty : string.Empty;

        var priceElement = await card.QuerySelectorAsync("span.product-card__price");
        var priceText = priceElement != null ? await priceElement.InnerTextAsync() : "0";

        var oldPriceElement = await card.QuerySelectorAsync("span.product-card__old-price");
        var oldPriceText = oldPriceElement != null ? await oldPriceElement.InnerTextAsync() : null;

        var monthlyInstallmentElement = await card.QuerySelectorAsync("span.product-card__installment-text span");
        var monthlyInstallmentText = monthlyInstallmentElement != null ? await monthlyInstallmentElement.InnerTextAsync() : null;

        var isInStock = await card.QuerySelectorAsync(".is-out-stock") == null;
        var onlineOnly = await card.QuerySelectorAsync(".tag--blue") != null;

        products.Add(new Product
        {
            Category = category,
            Title = title.Trim(),
            Price = ScrapHelper.ParsePrice(priceText.Trim()),
            OldPrice = !string.IsNullOrEmpty(oldPriceText) ? ScrapHelper.ParsePrice(oldPriceText) : null,
            ProductUrl = relativeUrl.StartsWith("http") ? relativeUrl : $"https://kontakt.az{relativeUrl}",
            MonthlyInstallment = !string.IsNullOrEmpty(monthlyInstallmentText) ? ScrapHelper.ParsePrice(monthlyInstallmentText) : null,
            IsInStock = isInStock,
            OnlineOnly = onlineOnly,
        });
    }
}
