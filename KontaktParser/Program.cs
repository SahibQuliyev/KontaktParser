using KontaktParser.Models;
using KontaktParser.Options;
using KontaktParser.Persistence;
using KontaktParser.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.Configure<ScraperSettings>(builder.Configuration.GetSection(ScraperSettings.SectionName));
builder.Services.Configure<KontaktSettings>(builder.Configuration.GetSection(KontaktSettings.SectionName));

builder.Services.AddScoped<KontaktScraperApi>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();

builder.Services.AddHostedService<ScraperBackgroundService>();

var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();
}

await host.RunAsync();
