using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using KontaktParser.Services;
using KontaktParser.Persistance;
using Microsoft.EntityFrameworkCore;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((context, services) =>
    {
        services.AddTransient<IScraperService, PlaywrightScraperService>();
        services.AddDbContext<AppDbContext>(options => options.UseSqlite("Data Source=app.db"));
        services.AddScoped<IProductRepository, ProductRepository>();
    })
    .Build();

using var scope = host.Services.CreateScope();
var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
db.Database.EnsureCreated();

var logger = host.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("Starting Kontakt.az Scraper (Playwright Mode)...");

var scraper = host.Services.GetRequiredService<IScraperService>();
var productRepository = host.Services.GetRequiredService<IProductRepository>();

var targetUrl = "https://kontakt.az/telefoniya/smartfonlar";

try
{
    var products = await scraper.ScrapeCategoryAsync(targetUrl);

    await productRepository.SaveProductsAsync(products);
}
catch (Exception ex)
{
    logger.LogError(ex, "Execution failed critically.");
}
