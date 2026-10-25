using KontaktParser.Models;

namespace KontaktParser.Persistance;

public interface IProductRepository
{
    public Task<int> SaveProductsAsync(
        IEnumerable<Product> entities,
        CancellationToken cancellationToken = default);
}
