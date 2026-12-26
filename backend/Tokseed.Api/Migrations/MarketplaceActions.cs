using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Tokseed.Api.Data;
using Tokseed.Api.Models;

namespace Tokseed.Api.Migrations;

[DbContext(typeof(CatalogDb))]
[Migration("20261215000000_MarketplaceActions")]
public sealed class MarketplaceActions : Migration
{
    protected override void Up(MigrationBuilder migration)
    {
        migration.CreateTable("MarketplaceActions", table => new
        {
            AccountId = table.Column<string>("TEXT"),
            ProductId = table.Column<int>("INTEGER"),
            Kind = table.Column<int>("INTEGER")
        }, constraints: table =>
        {
            table.PrimaryKey("PK_MarketplaceActions", row => new { row.AccountId, row.ProductId, row.Kind });
            table.ForeignKey("FK_MarketplaceActions_Accounts_AccountId", row => row.AccountId, "Accounts", "Id", onDelete: ReferentialAction.Cascade);
            table.ForeignKey("FK_MarketplaceActions_Products_ProductId", row => row.ProductId, "Products", "Id", onDelete: ReferentialAction.Cascade);
        });
        migration.CreateIndex("IX_MarketplaceActions_ProductId", "MarketplaceActions", "ProductId");
    }

    protected override void Down(MigrationBuilder migration) => migration.DropTable("MarketplaceActions");

    protected override void BuildTargetModel(ModelBuilder builder) => BuildModel(builder);

    internal static void BuildModel(ModelBuilder builder)
    {
        MigrationModels.BuildCurrentModel(builder);
        builder.Entity<MarketplaceAction>(entity =>
        {
            entity.ToTable("MarketplaceActions");
            entity.Property(item => item.AccountId).IsRequired();
            entity.Property(item => item.ProductId);
            entity.Property(item => item.Kind);
            entity.HasKey(item => new { item.AccountId, item.ProductId, item.Kind });
            entity.HasIndex(item => item.ProductId);
            entity.HasOne<Account>().WithMany().HasForeignKey(item => item.AccountId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Product>().WithMany().HasForeignKey(item => item.ProductId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
