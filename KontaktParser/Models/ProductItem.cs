namespace KontaktParser.Models;

public class ProductItem
{
    public string Title { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal? OldPrice { get; set; }
    public decimal? DiscountAmount { get; set; }
    public string Currency { get; set; } = "AZN";
    public string ProductUrl { get; set; } = string.Empty;
    public bool IsInStock { get; set; }
}
