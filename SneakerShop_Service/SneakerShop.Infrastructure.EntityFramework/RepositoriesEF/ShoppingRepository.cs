using Microsoft.EntityFrameworkCore;
using SneakerShop.Domain.Entities;
using SneakerShop.Domain.Repositories.Abstractions;

namespace SneakerShop.Infrastructure.EntityFramework.RepositoriesEF;

internal sealed class ShoppingRepository(ApplicationDbContext context) : IShoppingRepository
{
    public Task<User?> FindUserAsync(Guid userId, CancellationToken cancellationToken)
        => context.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Id == userId, cancellationToken);

    public Task<Cart?> FindCartAsync(Guid userId, CancellationToken cancellationToken)
        => Query<Cart>()
            .Include(cart => cart.User)
            .Include(cart => cart.Items).ThenInclude(item => item.ProductVariant).ThenInclude(variant => variant.Product)
            .SingleOrDefaultAsync(cart => EF.Property<Guid>(cart, "UserId") == userId, cancellationToken);

    public Task<Wishlist?> FindWishlistAsync(Guid userId, CancellationToken cancellationToken)
        => Query<Wishlist>()
            .Include(wishlist => wishlist.User)
            .Include(wishlist => wishlist.Items).ThenInclude(item => item.Product).ThenInclude(product => product.Brand)
            .Include(wishlist => wishlist.Items).ThenInclude(item => item.ProductVariant).ThenInclude(variant => variant.Product)
            .SingleOrDefaultAsync(wishlist => EF.Property<Guid>(wishlist, "UserId") == userId, cancellationToken);

    public async Task AddUserAsync(User user, Cart cart, Wishlist wishlist, CancellationToken cancellationToken)
    {
        context.AddRange(user, cart, wishlist);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<TResult> ChangeAsync<TResult>(
        Guid userId, Func<User, CancellationToken, Task<TResult>> change, CancellationToken cancellationToken)
    {
        // A previous operation in this scope may have loaded an older version of the aggregate.
        context.ChangeTracker.Clear();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            // Serialize changes for one owner, including creation of a missing cart or wishlist.
            var user = await context.Users
                .FromSqlInterpolated($"""SELECT * FROM "Users" WHERE "Id" = {userId} FOR NO KEY UPDATE""")
                .SingleOrDefaultAsync(cancellationToken)
                ?? throw new KeyNotFoundException($"User {userId} was not found.");
            var result = await change(user, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        finally
        {
            context.ChangeTracker.Clear();
        }
    }

    private IQueryable<TEntity> Query<TEntity>() where TEntity : class
        => context.Database.CurrentTransaction is null
            ? context.Set<TEntity>().AsNoTrackingWithIdentityResolution()
            : context.Set<TEntity>().AsTracking();

    public void Add(CartItem item) => context.Add(item);
    public void Add(WishlistItem item) => context.Add(item);
}
