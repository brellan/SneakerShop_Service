using SneakerShop.Domain.Enums;

namespace SneakerShop.WebHost.Responses;

public sealed record BrandResponse(Guid Id, string Name, string LogoUrl, string Description);

public sealed record ProductSummaryResponse(
    Guid Id, Guid BrandId, string BrandName, string Name, decimal BasePrice, Currency Currency, string MainImageUrl);

public sealed record ProductResponse(
    Guid Id, BrandResponse Brand, string Name, string Description, decimal BasePrice, Currency Currency,
    string MainImageUrl, IReadOnlyList<ProductVariantResponse> Variants);

public sealed record ProductVariantResponse(
    Guid Id, Guid ProductId, float Size, string Color, string Sku, int QuantityInStock,
    IReadOnlyList<string> AdditionalImages);
