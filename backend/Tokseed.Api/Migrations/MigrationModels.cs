using Microsoft.EntityFrameworkCore;
using Tokseed.Api.Models;

namespace Tokseed.Api.Migrations;

internal static class MigrationModels
{

    internal static void BuildCurrentModel(ModelBuilder builder)
    {
        BuildInitialModel(builder);
        builder.Entity<Account>(account =>
        {
            account.ToTable("Accounts");
            account.Property(item => item.Id);
            account.Property(item => item.UserName);
            account.Property(item => item.Email);
            account.Property(item => item.EmailConfirmed);
            account.Property(item => item.PasswordHash);
            account.Property(item => item.SecurityStamp);
            account.Property(item => item.IsAdministrator);
            account.Property(item => item.DisplayName).IsRequired();
            account.HasKey(item => item.Id);
            account.HasIndex(item => item.NormalizedEmail).IsUnique();
            account.HasIndex(item => item.NormalizedUserName).IsUnique();
            account.Property(item => item.ConcurrencyStamp).IsConcurrencyToken();
            account.Property(item => item.DisplayName).HasMaxLength(60);
        });
        builder.Entity<ProductPhoto>(photo =>
        {
            photo.ToTable("Photos");
            photo.Property(item => item.Bytes).IsRequired();
            photo.HasKey(item => item.ProductId);
            photo.Property(item => item.ProductId).ValueGeneratedNever();
            photo.HasOne<Product>().WithOne().HasForeignKey<ProductPhoto>(item => item.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    internal static void BuildInitialModel(ModelBuilder builder)
    {
        builder.Entity<ProductCategory>(category =>
        {
            category.ToTable("Categories");
            category.HasKey(item => item.Id);
            category.Property(item => item.Id).ValueGeneratedOnAdd();
            category.Property(item => item.Name).IsRequired();
            category.Property(item => item.Name).HasMaxLength(100);
            category.Property(item => item.Description).HasMaxLength(500);
        });
        builder.Entity<Product>(product =>
        {
            product.ToTable("Products");
            product.HasKey(item => item.Id);
            product.Property(item => item.Id).ValueGeneratedOnAdd();
            product.Property(item => item.Name).IsRequired();
            product.Property(item => item.Description).IsRequired();
            product.Property(item => item.SearchName).IsRequired();
            product.Property(item => item.PriceInCents);
            product.Property(item => item.Condition);
            product.Property(item => item.Status);
            product.Property(item => item.ImageUrl);
            product.HasIndex(item => item.CategoryId);
            product.Property(item => item.Name).HasMaxLength(100);
            product.Property(item => item.Description).HasMaxLength(2000);
            product.ToTable(table => table.HasCheckConstraint("CK_Products_Price", "PriceInCents BETWEEN 1 AND 999999999999"));
            product.HasIndex(item => item.PriceInCents);
            product.HasIndex(item => item.SellerId);
            product.HasOne(item => item.Category).WithMany(item => item.Products)
                .HasForeignKey(item => item.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
