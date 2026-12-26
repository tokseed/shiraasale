using Microsoft.EntityFrameworkCore;
using Tokseed.Api.Data;
using Tokseed.Api.Exceptions;
using Tokseed.Api.Models;

namespace Tokseed.Api.Services;

public sealed record SavedProduct(int Id, string Name);
public sealed record PurchaseInquiry(int Id, string Name, string BuyerName, string BuyerEmail);

public sealed class MarketplaceService(CatalogDb db)
{
    public Task<List<SavedProduct>> Favorites(string accountId, CancellationToken token) =>
        (from action in db.Set<MarketplaceAction>().AsNoTracking()
         join product in db.Products.AsNoTracking() on action.ProductId equals product.Id
         where action.AccountId == accountId && action.Kind == MarketplaceActionKind.Favorite
         orderby product.Id descending
         select new SavedProduct(product.Id, product.Name)).ToListAsync(token);

    public Task<List<PurchaseInquiry>> PurchaseRequests(string sellerId, CancellationToken token) =>
        (from action in db.Set<MarketplaceAction>().AsNoTracking()
         join product in db.Products.AsNoTracking() on action.ProductId equals product.Id
         join buyer in db.Accounts.AsNoTracking() on action.AccountId equals buyer.Id
         where product.SellerId == sellerId && action.Kind == MarketplaceActionKind.PurchaseRequest
         orderby product.Id descending
         select new PurchaseInquiry(product.Id, product.Name, buyer.DisplayName, buyer.Email!)).ToListAsync(token);

    public Task<bool> IsFavorite(string accountId, int id, CancellationToken token) =>
        db.Set<MarketplaceAction>().AnyAsync(item => item.AccountId == accountId && item.ProductId == id &&
            item.Kind == MarketplaceActionKind.Favorite, token);

    public async Task RemoveFavorite(string accountId, int id, CancellationToken token)
    {
        await db.Set<MarketplaceAction>().Where(item => item.AccountId == accountId && item.ProductId == id &&
            item.Kind == MarketplaceActionKind.Favorite).ExecuteDeleteAsync(token);
    }

    public async Task Save(string accountId, int id, MarketplaceActionKind kind, CancellationToken token)
    {
        var favorite = kind == MarketplaceActionKind.Favorite;
        var affected = await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO MarketplaceActions (AccountId, ProductId, Kind)
            SELECT {accountId}, "Id", {(int)kind} FROM Products
            WHERE "Id" = {id} AND ({favorite} OR
              ("Status" = {(int)ListingStatus.Active} AND "SellerId" <> {accountId}))
            ON CONFLICT(AccountId, ProductId, Kind) DO NOTHING
            """, token);
        if (affected != 0 || await db.Set<MarketplaceAction>().AnyAsync(item => item.AccountId == accountId &&
            item.ProductId == id && item.Kind == kind, token)) return;
        throw favorite ? new ApiException(404, "Товар не найден.")
            : new ApiException(409, "Запрос на покупку этого товара недоступен.");
    }
}
