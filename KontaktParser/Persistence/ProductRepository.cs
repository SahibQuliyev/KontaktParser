using KontaktParser.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace KontaktParser.Persistance;

public class ProductRepository : IProductRepository
{
    private readonly AppDbContext _context;
    private readonly ILogger<ProductRepository> _logger;

    public ProductRepository(AppDbContext context, ILogger<ProductRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<int> SaveProductsAsync(
        IEnumerable<Product> entities,
        CancellationToken cancellationToken = default)
    {
        var productEntities = entities.ToList();
        if (productEntities.Count == 0) return 0;

        var incomingUrls = productEntities.Select(p => p.ProductUrl).ToList();

        var existingProducts = await _context.Products
            .Where(p => incomingUrls.Contains(p.ProductUrl))
            .ToDictionaryAsync(p => p.ProductUrl, cancellationToken);

        foreach (var item in productEntities)
        {
            if (existingProducts.TryGetValue(item.ProductUrl, out var existing))
            {
                existing.Price = item.Price;
                existing.OldPrice = item.OldPrice;
                existing.IsInStock = item.IsInStock;
                existing.ScrapedAt = DateTime.UtcNow;
                existing.OnlineOnly = item.OnlineOnly;
            }
            else
            {
                _context.Products.Add(new Product
                {
                    Title = item.Title,
                    Price = item.Price,
                    OldPrice = item.OldPrice,
                    ProductUrl = item.ProductUrl,
                    IsInStock = item.IsInStock,
                    ScrapedAt = DateTime.UtcNow,
                    OnlineOnly = item.OnlineOnly
                });
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Batch of {Count} products saved/updated efficiently.", productEntities.Count);

        return productEntities.Count;
    }
}
