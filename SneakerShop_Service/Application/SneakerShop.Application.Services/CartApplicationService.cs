using AutoMapper;
using SneakerShop.Application.Models;
using SneakerShop.Application.Services.Abstractions;
using SneakerShop.Domain.Entities;
using SneakerShop.Domain.Exceptions;
using SneakerShop.Domain.Repositories.Abstractions;
using SneakerShop.ValueObjects;

namespace SneakerShop.Application.Services;

internal sealed class CartApplicationService(
    IShoppingRepository shopping, ICatalogRepository catalog, IMapper mapper) : ICartApplicationService
{
    public async Task<CartModel?> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var cart = await shopping.FindCartAsync(userId, cancellationToken);
        return cart is null ? null : mapper.Map<CartModel>(cart);
    }

    public Task<CartItemModel> AddAsync(Guid userId, CreateCartItemModel model, CancellationToken cancellationToken)
        => shopping.ChangeAsync(userId, async (user, token) =>
        {
            var quantity = mapper.Map<Quantity>(model.Quantity);
            var variant = await catalog.FindVariantAsync(model.VariantId, token)
                ?? throw new KeyNotFoundException($"Variant {model.VariantId} was not found.");
            var cart = await shopping.FindCartAsync(user.Id, token) ?? new Cart(user);
            var isNewItem = !cart.Items.Any(item => item.ProductVariant.Id == variant.Id);

            var item = user.AddToCart(cart, variant, quantity);
            if (isNewItem)
                shopping.Add(item);

            return mapper.Map<CartItemModel>(item);
        }, cancellationToken);

    public Task RemoveAsync(Guid userId, Guid itemId, CancellationToken cancellationToken)
        => shopping.ChangeAsync(userId, async (user, token) =>
        {
            var cart = await shopping.FindCartAsync(user.Id, token)
                ?? throw new CartItemNotFoundException(itemId);
            user.RemoveFromCart(cart, itemId);
            return true;
        }, cancellationToken);

    public Task ClearAsync(Guid userId, CancellationToken cancellationToken)
        => shopping.ChangeAsync(userId, async (user, token) =>
        {
            var cart = await shopping.FindCartAsync(user.Id, token);
            if (cart is not null)
                user.ClearCart(cart);

            return true;
        }, cancellationToken);
}
