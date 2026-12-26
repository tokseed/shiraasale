using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tokseed.Api.Models;

namespace Tokseed.Api.Configurations;

public sealed class MarketplaceActionConfiguration : IEntityTypeConfiguration<MarketplaceAction>
{
    public void Configure(EntityTypeBuilder<MarketplaceAction> entity)
    {
        entity.ToTable("MarketplaceActions");
        entity.HasKey(item => new { item.AccountId, item.ProductId, item.Kind });
        entity.HasIndex(item => item.ProductId);
        entity.HasOne<Account>().WithMany().HasForeignKey(item => item.AccountId).OnDelete(DeleteBehavior.Cascade);
        entity.HasOne<Product>().WithMany().HasForeignKey(item => item.ProductId).OnDelete(DeleteBehavior.Cascade);
    }
}
