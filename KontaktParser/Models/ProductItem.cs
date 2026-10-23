namespace KontaktParser.Models;

public class ProductItem
{
    public string Title { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public string Currency { get; init; } = "AZN";
    public string ProductUrl { get; init; } = string.Empty;
    public bool IsInStock { get; init; }
}
