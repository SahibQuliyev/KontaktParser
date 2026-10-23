using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using KontaktParser.Services;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((context, services) =>
    {
        services.AddHttpClient("KontaktClient", client =>
        {
            client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/155.0.0.0 Safari/537.36");
            client.DefaultRequestHeaders.Add("Accept-Language", "ru-RU,ru;q=0.9,en-US;q=0.8,en;q=0.7");
        });

        services.AddTransient<IScraperService, ApiScraperService>();
    })
    .Build();

var logger = host.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("Initialization of Kontakt.az (API Mode) scraper started...");

var scraper = host.Services.GetRequiredService<IScraperService>();

var targetApiUrl = "https://kontakt.az/smartfony-i-gadzhety/smartfony";

try
{
    var products = await scraper.ScrapeCategoryAsync(targetApiUrl);

    logger.LogInformation("Successfully scraped products from API: {Count}", products.Count());

    foreach (var product in products)
    {
        string stockStatus = product.IsInStock ? "In Stock" : "Out of Stock";
        Console.WriteLine($"- [{product.Price} {product.Currency}] {product.Title} | Status: {stockStatus}");
    }
}
catch (Exception ex)
{
    logger.LogError(ex, "Critical error occurred while executing.");
}
