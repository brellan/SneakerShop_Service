using AuctionTrading.Infrastructure.EntityFramework.RepositoriesEF;
using Microsoft.EntityFrameworkCore;
using SneakerShop.Domain.Entities;
using SneakerShop.Domain.Repositories.Abstractions;
using SneakerShop.ValueObjects;

namespace SneakerShop.Infrastructure.EntityFramework.RepositoriesEF;

public class UserRepository(ApplicationDbContext context)
    : EfRepository<User, Guid>(context), IUserRepository
{
    private readonly DbSet<User> _users = context.Set<User>();

    public override Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        => UsersWithShoppingLists().FirstOrDefaultAsync(user => user.Id == id, cancellationToken);

    public Task<User?> GetUserByUsernameAsync(string username, CancellationToken cancellationToken)
    {
        var nickname = new Nickname(username);
        return UsersWithShoppingLists().FirstOrDefaultAsync(user => user.Nickname.Equals(nickname), cancellationToken);
    }

    private IQueryable<User> UsersWithShoppingLists()
        => _users.Include(user => user.Cart).Include(user => user.Wishlist);
}
