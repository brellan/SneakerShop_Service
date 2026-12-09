namespace SneakerShop.WebHost.Requests;

public sealed record CreateUserRequest(string? Nickname);

public sealed record AddCartItemRequest(Guid VariantId, int Quantity = 1);

public sealed record AddWishlistItemRequest(Guid VariantId);
