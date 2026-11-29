using SneakerShop.Domain.Entities;

namespace SneakerShop.Domain.Repositories.Abstractions;

public interface IShoppingRepository
{
    Task<User?> FindUserAsync(Guid userId, CancellationToken cancellationToken);
    Task<Cart?> FindCartAsync(Guid userId, CancellationToken cancellationToken);
    Task<Wishlist?> FindWishlistAsync(Guid userId, CancellationToken cancellationToken);
    Task AddUserAsync(User user, Cart cart, Wishlist wishlist, CancellationToken cancellationToken);

    // The owner is locked until the aggregate changes are committed.
    Task<TResult> ChangeAsync<TResult>(
        Guid userId, Func<User, CancellationToken, Task<TResult>> change, CancellationToken cancellationToken);

    void Add(CartItem item);
    void Add(WishlistItem item);
}
