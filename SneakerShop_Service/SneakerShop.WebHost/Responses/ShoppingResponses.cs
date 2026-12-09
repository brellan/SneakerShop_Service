using SneakerShop.Domain.Enums;

namespace SneakerShop.WebHost.Responses;

public sealed record UserResponse(Guid Id, string Nickname);

public sealed record CartItemResponse(
    Guid Id, Guid ProductId, Guid VariantId, string ProductName, float Size, string Color,
    decimal PriceAtAdd, Currency Currency, int Quantity, decimal TotalPrice);

public sealed record CartTotalResponse(Currency Currency, decimal Amount);

public sealed record CartResponse(
    Guid Id, Guid UserId, IReadOnlyList<CartItemResponse> Items, IReadOnlyList<CartTotalResponse> Totals);

public sealed record WishlistItemResponse(Guid Id, ProductSummaryResponse Product, ProductVariantResponse Variant);

public sealed record WishlistResponse(Guid Id, Guid UserId, IReadOnlyList<WishlistItemResponse> Items);
