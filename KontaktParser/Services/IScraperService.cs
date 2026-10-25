using KontaktParser.Models;

namespace KontaktParser.Services;

public interface IScraperService
{
    public Task<IEnumerable<Product>> ScrapeCategoryAsync(string apiUrl, int maxPages = 0, CancellationToken cancellationToken = default);
}
