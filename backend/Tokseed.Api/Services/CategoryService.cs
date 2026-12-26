using System.Linq.Expressions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Tokseed.Api.Data;
using Tokseed.Api.DTOs;
using Tokseed.Api.Exceptions;
using Tokseed.Api.Interfaces;
using Tokseed.Api.Models;

namespace Tokseed.Api.Services;

public sealed class CategoryService(CatalogDb db) : ICategoryService
{
    private static readonly Expression<Func<ProductCategory, CategoryResult>> ToResult =
        category => new CategoryResult(category.Id, category.Name, category.Description);

    public Task<List<CategoryResult>> List(CancellationToken token) =>
        db.Categories.AsNoTracking().OrderBy(category => category.Name).ThenBy(category => category.Id)
            .Select(ToResult).ToListAsync(token);

    public async Task<CategoryResult> Get(int id, CancellationToken token) =>
        await db.Categories.AsNoTracking().Where(category => category.Id == id).Select(ToResult)
            .SingleOrDefaultAsync(token) ?? throw new ApiException(404, "Category not found.");

    public async Task<CategoryResult> Create(CategoryInput input, CancellationToken token)
    {
        var category = new ProductCategory();
        Apply(category, input);
        db.Categories.Add(category);
        await db.SaveChangesAsync(token);
        return new(category.Id, category.Name, category.Description);
    }

    public async Task Update(int id, CategoryInput input, CancellationToken token)
    {
        Apply(await Find(id, token), input);
        await Save(token);
    }

    public async Task Delete(int id, CancellationToken token)
    {
        db.Categories.Remove(await Find(id, token));
        try { await Save(token); }
        catch (DbUpdateException error) when (error.InnerException is SqliteException { SqliteExtendedErrorCode: 787 or 1811 })
        {
            throw new ApiException(409, "Move or delete the products before deleting their category.");
        }
    }

    private async Task Save(CancellationToken token)
    {
        try { await db.SaveChangesAsync(token); }
        catch (DbUpdateConcurrencyException) { throw new ApiException(404, "Category not found."); }
    }

    private async Task<ProductCategory> Find(int id, CancellationToken token) =>
        await db.Categories.FindAsync([id], token) ?? throw new ApiException(404, "Category not found.");

    private static void Apply(ProductCategory category, CategoryInput input)
    {
        category.Name = input.Name.Trim();
        category.Description = input.Description?.Trim();
    }
}
