using Microsoft.EntityFrameworkCore;
using Tokseed.Api.Models;

namespace Tokseed.Api.Data;

public sealed class CatalogDb(DbContextOptions<CatalogDb> options) : DbContext(options)
{
    public DbSet<ProductCategory> Categories => Set<ProductCategory>();
    public DbSet<Product> Products => Set<Product>();

    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<ProductPhoto> Photos => Set<ProductPhoto>();

    protected override void OnModelCreating(ModelBuilder builder) =>
        builder.ApplyConfigurationsFromAssembly(typeof(CatalogDb).Assembly);
}
