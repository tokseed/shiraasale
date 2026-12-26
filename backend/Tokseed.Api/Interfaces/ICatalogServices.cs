using Tokseed.Api.DTOs;

namespace Tokseed.Api.Interfaces;

public interface ICategoryService
{
    Task<List<CategoryResult>> List(CancellationToken token);
    Task<CategoryResult> Get(int id, CancellationToken token);
    Task<CategoryResult> Create(CategoryInput input, CancellationToken token);
    Task Update(int id, CategoryInput input, CancellationToken token);
    Task Delete(int id, CancellationToken token);
}

public interface IProductService
{
    Task<(List<ProductResult> Items, int? Total)> List(ProductQuery filter, string? seller, CancellationToken token);
    Task<SellerResult> Seller(int id, CancellationToken token);
    Task<ProductResult> Get(int id, CancellationToken token);
    Task<ProductResult> Create(ProductInput input, string? seller, CancellationToken token);
    Task Update(int id, ProductInput input, string? seller, CancellationToken token);
    Task Delete(int id, string? seller, CancellationToken token);
}
