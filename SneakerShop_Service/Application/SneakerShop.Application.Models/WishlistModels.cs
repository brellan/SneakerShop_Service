namespace SneakerShop.Application.Models;

public sealed record CreateWishlistItemModel(Guid VariantId);

public sealed record WishlistItemModel(Guid Id, ProductSummaryModel Product, ProductVariantModel Variant);

public sealed record WishlistModel(Guid Id, Guid UserId, IReadOnlyList<WishlistItemModel> Items);
