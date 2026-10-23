using KontaktParser.Models;

namespace KontaktParser.Services;

public interface IScraperService
{
    public Task<IEnumerable<ProductItem>> ScrapeCategoryAsync(string apiUrl, CancellationToken cancellationToken = default);
}
