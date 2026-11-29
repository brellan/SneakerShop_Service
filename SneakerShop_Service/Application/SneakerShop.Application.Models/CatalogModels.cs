using SneakerShop.Domain.Enums;

namespace SneakerShop.Application.Models;

public sealed record CatalogFilterModel(
    Guid? BrandId = null,
    float? Size = null,
    decimal? MinPrice = null,
    decimal? MaxPrice = null,
    Currency? Currency = null);

public sealed record CreateBrandModel(string Name, string LogoUrl, string Description);

public sealed record CreateProductModel(
    Guid BrandId, string Name, string Description, decimal BasePrice, Currency Currency, string MainImageUrl);

public sealed record CreateProductVariantModel(
    Guid ProductId, float Size, string Color, string Sku, int QuantityInStock,
    IReadOnlyList<string>? AdditionalImages = null);

public sealed record BrandModel(Guid Id, string Name, string LogoUrl, string Description);

public sealed record ProductSummaryModel(
    Guid Id, Guid BrandId, string BrandName, string Name, decimal BasePrice, Currency Currency, string MainImageUrl);

public sealed record ProductModel(
    Guid Id, BrandModel Brand, string Name, string Description, decimal BasePrice, Currency Currency,
    string MainImageUrl, IReadOnlyList<ProductVariantModel> Variants);

public sealed record ProductVariantModel(
    Guid Id, Guid ProductId, float Size, string Color, string Sku, int QuantityInStock,
    IReadOnlyList<string> AdditionalImages);
