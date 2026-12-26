using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Tokseed.Api.Data;

namespace Tokseed.Api.Migrations;

[DbContext(typeof(CatalogDb))]
[Migration("20261214010000_ListingsAndAccounts")]
public sealed class ListingsAndAccounts : Migration
{
    protected override void Up(MigrationBuilder migration)
    {
        migration.CreateTable("Accounts", table => new
        {
            Id = table.Column<string>("TEXT"),
            UserName = table.Column<string>("TEXT", nullable: true),
            NormalizedUserName = table.Column<string>("TEXT", nullable: true),
            Email = table.Column<string>("TEXT", nullable: true),
            NormalizedEmail = table.Column<string>("TEXT", nullable: true),
            EmailConfirmed = table.Column<bool>("INTEGER"),
            PasswordHash = table.Column<string>("TEXT", nullable: true),
            SecurityStamp = table.Column<string>("TEXT", nullable: true),
            ConcurrencyStamp = table.Column<string>("TEXT", nullable: true),
            DisplayName = table.Column<string>("TEXT", maxLength: 60),
            IsAdministrator = table.Column<bool>("INTEGER")
        }, constraints: table => table.PrimaryKey("PK_Accounts", row => row.Id));
        migration.CreateIndex("IX_Accounts_NormalizedEmail", "Accounts", "NormalizedEmail", unique: true);
        migration.CreateIndex("IX_Accounts_NormalizedUserName", "Accounts", "NormalizedUserName", unique: true);

        migration.CreateTable("Photos", table => new
        {
            ProductId = table.Column<int>("INTEGER"),
            Bytes = table.Column<byte[]>("BLOB")
        }, constraints: table =>
        {
            table.PrimaryKey("PK_Photos", row => row.ProductId);
            table.ForeignKey("FK_Photos_Products_ProductId", row => row.ProductId, "Products",
                "Id", onDelete: ReferentialAction.Cascade);
        });
    }

    protected override void Down(MigrationBuilder migration)
    {
        migration.DropTable("Photos");
        migration.DropTable("Accounts");
    }

    protected override void BuildTargetModel(ModelBuilder builder) => MigrationModels.BuildCurrentModel(builder);
}
