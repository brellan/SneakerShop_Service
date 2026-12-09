using System.Text.Json.Serialization;
using SneakerShop.Domain.Enums;

namespace SneakerShop.WebHost.Requests;

public sealed record ProductFilterRequest
{
    public Guid? BrandId { get; init; }
    public float? Size { get; init; }
    public decimal? MinPrice { get; init; }
    public decimal? MaxPrice { get; init; }
    public Currency? Currency { get; init; }
}

public sealed record CreateBrandRequest(string? Name, string? LogoUrl, string? Description);

public sealed record CreateProductRequest(
    Guid BrandId, string? Name, string? Description, decimal BasePrice, Currency? Currency, string? MainImageUrl);

public sealed record CreateProductVariantRequest(
    float Size, string? Color, string? Sku, int? QuantityInStock, IReadOnlyList<string>? AdditionalImages = null)
{
    [JsonIgnore]
    public Guid ProductId { get; init; }
}
