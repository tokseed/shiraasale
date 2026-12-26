using System.ComponentModel.DataAnnotations;
using Tokseed.Api.Models;

namespace Tokseed.Api.DTOs;

public sealed class CategoryInput
{
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [StringLength(500)] public string? Description { get; set; }
}

public sealed record CategoryResult(int Id, string Name, string? Description);

public sealed class ProductInput
{
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [Required, StringLength(2000)] public string Description { get; set; } = "";
    [Required, Price] public decimal? Price { get; set; }
    [Range(1, int.MaxValue)] public int CategoryId { get; set; }
    [EnumDataType(typeof(ProductCondition))] public ProductCondition Condition { get; set; }
    [EnumDataType(typeof(ListingStatus))] public ListingStatus Status { get; set; }
}

public sealed record ProductResult(int Id, string Name, string Description, decimal Price,
    int CategoryId, string CategoryName, ProductCondition Condition, string? ImageUrl,
    string? SellerId, ListingStatus Status);

[AttributeUsage(AttributeTargets.Property)]
public sealed class PriceAttribute : ValidationAttribute
{
    public PriceAttribute() : base("Enter a positive price up to 9999999999.99 with at most two decimal places.") { }

    public override bool IsValid(object? value) => value is null ||
        value is decimal amount && amount > 0 && amount <= 9999999999.99m &&
        ((decimal.GetBits(amount)[3] >> 16) & 0xFF) <= 2;
}

public sealed class ProductQuery : IValidatableObject
{
    [StringLength(100)] public string? Search { get; set; }
    [Range(1, int.MaxValue)] public int? CategoryId { get; set; }
    public ProductCondition? Condition { get; set; }
    [Price] public decimal? MinPrice { get; set; }
    [Price] public decimal? MaxPrice { get; set; }
    [RegularExpression("price_asc|price_desc")] public string? Sort { get; set; }
    [Range(1, 1000000)] public int? Page { get; set; }
    [Range(1, 100)] public int? PageSize { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Condition is ProductCondition condition && !Enum.IsDefined(condition))
            yield return new ValidationResult("Unknown condition.", [nameof(Condition)]);
        if (MinPrice > MaxPrice)
            yield return new ValidationResult("Minimum price exceeds maximum price.", [nameof(MinPrice)]);
    }
}
