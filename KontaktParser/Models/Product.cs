namespace KontaktParser.Models;

public class Product
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal? OldPrice { get; set; }
    public string ProductUrl { get; set; } = string.Empty;
    public bool IsInStock { get; set; }
    public bool OnlineOnly { get; set; }
    public DateTimeOffset ScrapedAt { get; set; } = DateTimeOffset.UtcNow;
}
