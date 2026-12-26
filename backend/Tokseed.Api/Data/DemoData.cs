using Microsoft.EntityFrameworkCore;
using Tokseed.Api.Models;

namespace Tokseed.Api.Data;

public static class DemoData
{
    public static async Task Seed(CatalogDb db)
    {
        if (await db.Categories.AnyAsync()) return;

        ProductCategory[] categories =
        [
            new() { Name = "Clothing" }, new() { Name = "Electronics" }, new() { Name = "Furniture" },
            new() { Name = "Accessories" }, new() { Name = "Books" }
        ];
        db.Categories.AddRange(categories);
        db.Products.AddRange(
            new() { Name = "Кожаная куртка", Description = "Винтажная чёрная кожаная куртка.",
                Price = 85, Condition = ProductCondition.Used, Category = categories[0], ImageUrl = "/assets/generated/jacket.png" },
            new() { Name = "Наушники", Description = "Полноразмерные студийные наушники.",
                Price = 120, Category = categories[1], ImageUrl = "/assets/generated/headphones.png" },
            new() { Name = "Стул винтажный", Description = "Чёрный стул на хромированной раме.",
                Price = 95, Condition = ProductCondition.Used, Category = categories[2], ImageUrl = "/assets/generated/chair.png" },
            new() { Name = "Сумка", Description = "Хлопковая сумка натурального цвета.",
                Price = 25, Category = categories[3], ImageUrl = "/assets/generated/bag.png" });
        foreach (var product in db.Products.Local) product.SearchName = product.Name.ToLowerInvariant();
        await db.SaveChangesAsync();
    }
}
