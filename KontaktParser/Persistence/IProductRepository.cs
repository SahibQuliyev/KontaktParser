using KontaktParser.Models;

namespace KontaktParser.Persistence;

public interface IProductRepository
{
    public Task<int> SaveProductsAsync(
        IEnumerable<Product> entities,
        CancellationToken cancellationToken = default);
}
