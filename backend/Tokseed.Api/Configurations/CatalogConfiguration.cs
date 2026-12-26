using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tokseed.Api.Models;

namespace Tokseed.Api.Configurations;

public sealed class CategoryConfiguration : IEntityTypeConfiguration<ProductCategory>
{
    public void Configure(EntityTypeBuilder<ProductCategory> builder)
    {
        builder.Property(category => category.Name).HasMaxLength(100);
        builder.Property(category => category.Description).HasMaxLength(500);
    }
}

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.Property(product => product.Name).HasMaxLength(100);
        builder.Property(product => product.Description).HasMaxLength(2000);
        builder.Ignore(product => product.Price);
        builder.ToTable(table => table.HasCheckConstraint("CK_Products_Price", "PriceInCents BETWEEN 1 AND 999999999999"));
        builder.HasIndex(product => product.PriceInCents);
        builder.HasIndex(product => product.SellerId);
        builder.HasOne(product => product.Category).WithMany(category => category.Products)
            .HasForeignKey(product => product.CategoryId).OnDelete(DeleteBehavior.Restrict);
    }
}
