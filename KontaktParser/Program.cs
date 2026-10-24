using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using KontaktParser.Services;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((context, services) =>
    {
        // Register Playwright Scraper Service
        services.AddTransient<IScraperService, PlaywrightScraperService>();
    })
    .Build();

var logger = host.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("Starting Kontakt.az Scraper (Playwright Mode)...");

var scraper = host.Services.GetRequiredService<IScraperService>();

var targetUrl = "https://kontakt.az/telefoniya/smartfonlar";

try
{
    var products = await scraper.ScrapeCategoryAsync(targetUrl);

    logger.LogInformation("Successfully scraped {Count} products!", products.Count());

    foreach (var product in products)
    {
        string oldPriceInfo = product.OldPrice.HasValue ? $" (Old: {product.OldPrice} AZN)" : string.Empty;
        Console.WriteLine($"- [{product.Price} AZN]{oldPriceInfo} {product.Title} \n  URL: {product.ProductUrl}\n");
    }
}
catch (Exception ex)
{
    logger.LogError(ex, "Execution failed critically.");
}
