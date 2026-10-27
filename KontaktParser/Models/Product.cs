namespace KontaktParser.Models;

public class Product
{
    public int Id { get; set; }
    public required ProductCategory Category { get; set; }
    public required string Title { get; set; }
    public decimal Price { get; set; }
    public decimal? OldPrice { get; set; }
    public decimal? MonthlyInstallment { get; set; }
    public required string ProductUrl { get; set; }
    public bool IsInStock { get; set; }
    public bool OnlineOnly { get; set; }
    public DateTimeOffset ScrapedAt { get; set; } = DateTimeOffset.UtcNow;
}
