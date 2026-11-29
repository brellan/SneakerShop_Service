using SneakerShop.Application.Models;

namespace SneakerShop.Application.Services.Abstractions;

public interface IUserApplicationService
{
    Task<UserModel?> GetAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserModel> CreateAsync(CreateUserModel model, CancellationToken cancellationToken = default);
}
