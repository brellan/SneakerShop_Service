namespace SneakerShop.Domain.Exceptions;

public sealed class WishlistItemNotFoundException(Guid itemId)
    : InvalidOperationException($"Wishlist item with id {itemId} was not found.");
