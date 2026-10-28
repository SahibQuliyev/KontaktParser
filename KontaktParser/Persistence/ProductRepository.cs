using KontaktParser.Models;
using Microsoft.EntityFrameworkCore;

namespace KontaktParser.Persistence;

public class ProductRepository : IProductRepository
{
    private readonly AppDbContext _context;

    public ProductRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<int> SaveProductsAsync(
        IEnumerable<Product> entities,
        CancellationToken cancellationToken = default)
    {
        var products = entities
        .DistinctBy(p => p.ProductUrl)
        .ToList();

        if (products.Count == 0) return 0;

        var incomingUrls = products.Select(p => p.ProductUrl).ToList();

        var existingProducts = await _context.Products
            .Where(p => incomingUrls.Contains(p.ProductUrl))
            .ToDictionaryAsync(p => p.ProductUrl, cancellationToken);

        foreach (var product in products)
        {
            if (existingProducts.TryGetValue(product.ProductUrl, out var existing))
            {
                Update(existing, product);
            }
            else
            {
                _context.Products.Add(product);
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        return products.Count;
    }

    private void Update(Product existing, Product product)
    {
        var hasChanges =
            existing.Price != product.Price ||
            existing.OldPrice != product.OldPrice ||
            existing.IsInStock != product.IsInStock ||
            existing.OnlineOnly != product.OnlineOnly ||
            existing.MonthlyInstallment != product.MonthlyInstallment;

        if (hasChanges)
        {
            existing.Price = product.Price;
            existing.OldPrice = product.OldPrice;
            existing.IsInStock = product.IsInStock;
            existing.OnlineOnly = product.OnlineOnly;
            existing.MonthlyInstallment = product.MonthlyInstallment;
            existing.ScrapedAt = DateTime.UtcNow;
        }
    }
}
