using System.Text.Json.Serialization;

using KontaktParser.Models;
using KontaktParser.Options;
using KontaktParser.Persistence;
using KontaktParser.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.Configure<ScraperSettings>(builder.Configuration.GetSection(ScraperSettings.SectionName));
builder.Services.Configure<KontaktSettings>(builder.Configuration.GetSection(KontaktSettings.SectionName));
builder.Services.Configure<BackgroundServiceSettings>(builder.Configuration.GetSection(BackgroundServiceSettings.SectionName));

builder.Services.AddScoped<KontaktScraperApi>();
builder.Services.AddScoped<ScraperService>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddHostedService<ScraperBackgroundService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/api/categories", () => Enum.GetNames<ProductCategory>());

app.MapPost("/api/scraper/run", async (
    ProductCategory category,
    KontaktScraperApi scraperApi,
    CancellationToken ct) =>
{
    var products = await scraperApi.ScrapAsync(category, ct);
    return Results.Ok(products);
});

await app.RunAsync();
