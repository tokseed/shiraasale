using System.Linq.Expressions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Tokseed.Api.Data;
using Tokseed.Api.DTOs;
using Tokseed.Api.Exceptions;
using Tokseed.Api.Interfaces;
using Tokseed.Api.Models;

namespace Tokseed.Api.Services;

public sealed class ProductService(CatalogDb db) : IProductService
{
    private static readonly Expression<Func<Product, ProductResult>> ToResult = product => new(
        product.Id, product.Name, product.Description, AsPrice(product.PriceInCents), product.CategoryId,
        product.Category.Name, product.Condition, product.ImageUrl, product.SellerId, product.Status);

    private static decimal AsPrice(long cents) => cents / 100m;

    public async Task<(List<ProductResult> Items, int? Total)> List(ProductQuery filter, string? seller, CancellationToken token)
    {
        var products = db.Products.AsNoTracking();
        if (seller != null) products = products.Where(product => product.SellerId == seller);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var name = filter.Search.Trim().ToLowerInvariant();
            products = products.Where(product => product.SearchName.Contains(name));
        }
        if (filter.CategoryId is int category) products = products.Where(product => product.CategoryId == category);
        if (filter.Condition is ProductCondition condition) products = products.Where(product => product.Condition == condition);
        if (filter.MinPrice is decimal min)
        {
            var cents = (long)(min * 100m);
            products = products.Where(product => product.PriceInCents >= cents);
        }
        if (filter.MaxPrice is decimal max)
        {
            var cents = (long)(max * 100m);
            products = products.Where(product => product.PriceInCents <= cents);
        }

        products = filter.Sort switch
        {
            "price_asc" => products.OrderBy(product => product.PriceInCents).ThenBy(product => product.Id),
            "price_desc" => products.OrderByDescending(product => product.PriceInCents).ThenBy(product => product.Id),
            _ => products.OrderBy(product => product.Id)
        };

        int? total = null;
        if (filter.Page != null || filter.PageSize != null)
        {
            total = await products.CountAsync(token);
            var size = filter.PageSize ?? 24;
            products = products.Skip(((filter.Page ?? 1) - 1) * size).Take(size);
        }

        return (await products.Select(ToResult).ToListAsync(token), total);
    }

    public async Task<ProductResult> Get(int id, CancellationToken token) =>
        await db.Products.AsNoTracking().Where(product => product.Id == id).Select(ToResult)
            .SingleOrDefaultAsync(token) ?? throw new ApiException(404, "Product not found.");

    public async Task<SellerResult> Seller(int id, CancellationToken token) =>
        await (from product in db.Products.AsNoTracking()
               join account in db.Accounts.AsNoTracking() on product.SellerId equals account.Id
               where product.Id == id
               select new SellerResult(account.DisplayName)).SingleOrDefaultAsync(token)
        ?? throw new ApiException(404, "Seller information is unavailable.");

    public async Task<ProductResult> Create(ProductInput input, string? seller, CancellationToken token)
    {
        var product = new Product { SellerId = seller };
        await Apply(product, input, token);
        db.Products.Add(product);
        await Save(token);
        return await Get(product.Id, token);
    }

    public async Task Update(int id, ProductInput input, string? seller, CancellationToken token)
    {
        var product = await FindOwned(id, seller, token);
        await Apply(product, input, token);
        await Save(token);
    }

    public async Task Delete(int id, string? seller, CancellationToken token)
    {
        db.Products.Remove(await FindOwned(id, seller, token));
        await Save(token);
    }

    private async Task Apply(Product product, ProductInput input, CancellationToken token)
    {
        if (!await db.Categories.AnyAsync(category => category.Id == input.CategoryId, token))
            throw new ApiException(400, "Category does not exist.");

        product.Name = input.Name.Trim();
        product.SearchName = product.Name.ToLowerInvariant();
        product.Description = input.Description.Trim();
        product.Price = input.Price!.Value;
        product.CategoryId = input.CategoryId;
        product.Condition = input.Condition;
        product.Status = input.Status;
    }

    private async Task<Product> FindOwned(int id, string? seller, CancellationToken token)
    {
        var product = await db.Products.FindAsync([id], token) ?? throw new ApiException(404, "Product not found.");
        if (seller != null && product.SellerId != seller) throw new ApiException(403, "This listing belongs to another seller.");
        return product;
    }

    private async Task Save(CancellationToken token)
    {
        try { await db.SaveChangesAsync(token); }
        catch (DbUpdateConcurrencyException) { throw new ApiException(404, "Product not found."); }
        catch (DbUpdateException error) when (error.InnerException is SqliteException { SqliteExtendedErrorCode: 787 })
        {
            throw new ApiException(400, "Category does not exist.");
        }
    }
}
