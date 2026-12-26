using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Tokseed.Api.Data;

namespace Tokseed.Api.Migrations;

[DbContext(typeof(CatalogDb))]
[Migration("20261214000000_InitialCatalog")]
public sealed class InitialCatalog : Migration
{
    protected override void Up(MigrationBuilder migration)
    {
        migration.CreateTable("Categories", table => new
        {
            Id = table.Column<int>("INTEGER").Annotation("Sqlite:Autoincrement", true),
            Name = table.Column<string>("TEXT", maxLength: 100),
            Description = table.Column<string>("TEXT", maxLength: 500, nullable: true)
        }, constraints: table => table.PrimaryKey("PK_Categories", row => row.Id));
        migration.CreateTable("Products", table => new
        {
            Id = table.Column<int>("INTEGER").Annotation("Sqlite:Autoincrement", true),
            Name = table.Column<string>("TEXT", maxLength: 100),
            Description = table.Column<string>("TEXT", maxLength: 2000),
            SearchName = table.Column<string>("TEXT"),
            PriceInCents = table.Column<long>("INTEGER"),
            CategoryId = table.Column<int>("INTEGER"),
            Condition = table.Column<int>("INTEGER"),
            ImageUrl = table.Column<string>("TEXT", nullable: true),
            SellerId = table.Column<string>("TEXT", nullable: true),
            Status = table.Column<int>("INTEGER")
        }, constraints: table =>
        {
            table.PrimaryKey("PK_Products", row => row.Id);
            table.CheckConstraint("CK_Products_Price", "PriceInCents BETWEEN 1 AND 999999999999");
            table.ForeignKey("FK_Products_Categories_CategoryId", row => row.CategoryId, "Categories",
                "Id", onDelete: ReferentialAction.Restrict);
        });
        migration.CreateIndex("IX_Products_CategoryId", "Products", "CategoryId");
        migration.CreateIndex("IX_Products_PriceInCents", "Products", "PriceInCents");
        migration.CreateIndex("IX_Products_SellerId", "Products", "SellerId");
    }

    protected override void Down(MigrationBuilder migration)
    {
        migration.DropTable("Products");
        migration.DropTable("Categories");
    }

    protected override void BuildTargetModel(ModelBuilder builder) => MigrationModels.BuildInitialModel(builder);
}

