using SneakerShop.Domain.Enums;

namespace SneakerShop.Application.Models;

public sealed record CreateCartItemModel(Guid VariantId, int Quantity = 1);

public sealed record CartItemModel(
    Guid Id, Guid ProductId, Guid VariantId, string ProductName, float Size, string Color,
    decimal PriceAtAdd, Currency Currency, int Quantity, decimal TotalPrice);

public sealed record CartTotalModel(Currency Currency, decimal Amount);

public sealed record CartModel(Guid Id, Guid UserId, IReadOnlyList<CartItemModel> Items, IReadOnlyList<CartTotalModel> Totals);
