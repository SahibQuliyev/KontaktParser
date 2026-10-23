using System.Text.Json.Serialization;

namespace KontaktParser.Models;

public class ProductResponse
{
    [JsonPropertyName("products")]
    public List<ProductDto> Products { get; set; } = [];
}

public class ProductDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("sku")]
    public string Sku { get; set; } = string.Empty;

    [JsonPropertyName("url_key")]
    public string UrlKey { get; set; } = string.Empty;

    [JsonPropertyName("stock_item")]
    public StockItem? StockItem { get; set; }

    [JsonPropertyName("price_range")]
    public PriceRange? PriceRange { get; set; }
}

public class StockItem
{
    [JsonPropertyName("in_stock")]
    public bool InStock { get; set; }
}

public class PriceRange
{
    [JsonPropertyName("minimum_price")]
    public MinimumPrice? MinimumPrice { get; set; }
}

public class MinimumPrice
{
    [JsonPropertyName("regular_price")]
    public PriceDetails? RegularPrice { get; set; }

    [JsonPropertyName("final_price")]
    public PriceDetails? FinalPrice { get; set; }
}

public class PriceDetails
{
    [JsonPropertyName("value")]
    public decimal Value { get; set; }

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = "AZN";
}
