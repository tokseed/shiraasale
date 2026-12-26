namespace Tokseed.Api.Models;

public enum ProductCondition { New, Used }
public enum ListingStatus { Active, Sold }

public sealed class ProductCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public ICollection<Product> Products { get; } = [];
}

public sealed class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string SearchName { get; set; } = "";
    public long PriceInCents { get; private set; }
    public decimal Price
    {
        get => PriceInCents / 100m;
        set => PriceInCents = checked((long)(value * 100m));
    }
    public int CategoryId { get; set; }
    public ProductCategory Category { get; set; } = null!;
    public ProductCondition Condition { get; set; }
    public string? ImageUrl { get; set; }
    public string? SellerId { get; set; }
    public ListingStatus Status { get; set; }
}
