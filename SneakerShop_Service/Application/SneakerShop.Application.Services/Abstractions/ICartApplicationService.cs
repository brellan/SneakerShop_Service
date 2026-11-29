using SneakerShop.Application.Models;

namespace SneakerShop.Application.Services.Abstractions;

public interface ICartApplicationService
{
    Task<CartModel?> GetAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<CartItemModel> AddAsync(Guid userId, CreateCartItemModel model, CancellationToken cancellationToken = default);
    Task RemoveAsync(Guid userId, Guid itemId, CancellationToken cancellationToken = default);
    Task ClearAsync(Guid userId, CancellationToken cancellationToken = default);
}
