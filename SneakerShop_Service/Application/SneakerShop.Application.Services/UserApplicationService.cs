using AutoMapper;
using SneakerShop.Application.Models;
using SneakerShop.Application.Services.Abstractions;
using SneakerShop.Domain.Entities;
using SneakerShop.Domain.Repositories.Abstractions;

namespace SneakerShop.Application.Services;

internal sealed class UserApplicationService(IShoppingRepository repository, IMapper mapper) : IUserApplicationService
{
    public async Task<UserModel?> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await repository.FindUserAsync(userId, cancellationToken);
        return user is null ? null : mapper.Map<UserModel>(user);
    }

    public async Task<UserModel> CreateAsync(CreateUserModel model, CancellationToken cancellationToken)
    {
        var user = mapper.Map<User>(model);
        await repository.AddUserAsync(user, new Cart(user), new Wishlist(user), cancellationToken);
        return mapper.Map<UserModel>(user);
    }
}
