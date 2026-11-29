using SneakerShop.Application.Models;

namespace SneakerShop.Application.Services.Abstractions;

public interface IWishlistApplicationService
{
    Task<WishlistModel?> GetAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<WishlistItemModel> AddAsync(Guid userId, CreateWishlistItemModel model, CancellationToken cancellationToken = default);
    Task RemoveAsync(Guid userId, Guid itemId, CancellationToken cancellationToken = default);
    Task ClearAsync(Guid userId, CancellationToken cancellationToken = default);
}
