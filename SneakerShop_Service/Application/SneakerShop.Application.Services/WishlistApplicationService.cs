using AutoMapper;
using SneakerShop.Application.Models;
using SneakerShop.Application.Services.Abstractions;
using SneakerShop.Domain.Entities;
using SneakerShop.Domain.Exceptions;
using SneakerShop.Domain.Repositories.Abstractions;

namespace SneakerShop.Application.Services;

internal sealed class WishlistApplicationService(
    IShoppingRepository shopping, ICatalogRepository catalog, IMapper mapper) : IWishlistApplicationService
{
    public async Task<WishlistModel?> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var wishlist = await shopping.FindWishlistAsync(userId, cancellationToken);
        return wishlist is null ? null : mapper.Map<WishlistModel>(wishlist);
    }

    public Task<WishlistItemModel> AddAsync(Guid userId, CreateWishlistItemModel model, CancellationToken cancellationToken)
        => shopping.ChangeAsync(userId, async (user, token) =>
        {
            var variant = await catalog.FindVariantAsync(model.VariantId, token)
                ?? throw new KeyNotFoundException($"Variant {model.VariantId} was not found.");
            var wishlist = await shopping.FindWishlistAsync(user.Id, token) ?? new Wishlist(user);
            var alreadyAdded = user.IsInWishlist(wishlist, variant.Id);
            if (!alreadyAdded)
                variant.Product.CheckActive();

            var item = user.AddToWishlist(wishlist, variant);
            if (!alreadyAdded)
                shopping.Add(item);

            return mapper.Map<WishlistItemModel>(item);
        }, cancellationToken);

    public Task RemoveAsync(Guid userId, Guid itemId, CancellationToken cancellationToken)
        => shopping.ChangeAsync(userId, async (user, token) =>
        {
            var wishlist = await shopping.FindWishlistAsync(user.Id, token)
                ?? throw new WishlistItemNotFoundException(itemId);
            user.RemoveFromWishlist(wishlist, itemId);
            return true;
        }, cancellationToken);

    public Task ClearAsync(Guid userId, CancellationToken cancellationToken)
        => shopping.ChangeAsync(userId, async (user, token) =>
        {
            var wishlist = await shopping.FindWishlistAsync(user.Id, token);
            wishlist?.Clear(user);
            return true;
        }, cancellationToken);
}
