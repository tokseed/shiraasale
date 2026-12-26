namespace Tokseed.Api.Models;

public enum MarketplaceActionKind { Favorite, PurchaseRequest }

public sealed class MarketplaceAction
{
    public string AccountId { get; set; } = "";
    public int ProductId { get; set; }
    public MarketplaceActionKind Kind { get; set; }
}
