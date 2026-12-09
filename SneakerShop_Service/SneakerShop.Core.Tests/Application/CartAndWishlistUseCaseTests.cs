using Microsoft.Extensions.DependencyInjection;
using Moq;
using SneakerShop.Application.Models;
using SneakerShop.Application.Services.Abstractions;
using SneakerShop.Core.Tests.TestSupport;
using SneakerShop.Domain.Entities;
using SneakerShop.Domain.Exceptions;
using SneakerShop.Domain.Repositories.Abstractions;
using SneakerShop.ValueObjects;
using Xunit;

namespace SneakerShop.Core.Tests.Application;

public sealed class CartAndWishlistUseCaseTests : IDisposable
{
    private readonly Mock<IShoppingRepository> _shopping = new(MockBehavior.Strict);
    private readonly Mock<ICatalogRepository> _catalog = new(MockBehavior.Strict);
    private readonly User _owner = new(new Nickname("Runner"));
    private readonly ApplicationTestScope _scope;

    public CartAndWishlistUseCaseTests()
    {
        _scope = new ApplicationTestScope(services => services
            .AddSingleton(_shopping.Object)
            .AddSingleton(_catalog.Object));
    }

    [Fact]
    public async Task AddToCart_NewVariant_RegistersARealCartItemForSaving()
    {
        var variant = DomainSamples.CreateVariant();
        SetUpVariant(variant);
        SetUpOwnerAction<CartItemModel>();
        _shopping.Setup(repository => repository.FindCartAsync(_owner.Id, CancellationToken.None)).ReturnsAsync((Cart?)null);
        _shopping.Setup(repository => repository.Add(It.IsAny<CartItem>()));

        var item = await _scope.Get<ICartApplicationService>().AddAsync(_owner.Id, new(variant.Id, 2));

        Assert.Equal(variant.Id, item.VariantId);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(139.90m, item.TotalPrice);
        _shopping.Verify(repository => repository.Add(It.Is<CartItem>(entity => entity.Id == item.Id &&
            entity.Cart.User == _owner && entity.ProductVariant == variant && entity.Quantity.Value == 2)), Times.Once());
    }

    [Fact]
    public async Task AddToCart_ExistingVariant_UpdatesTheLineWithoutRegisteringADuplicate()
    {
        var variant = DomainSamples.CreateVariant();
        var cart = new Cart(_owner);
        var existing = cart.AddItem(_owner, variant, new Quantity(2));
        SetUpVariant(variant);
        SetUpOwnerAction<CartItemModel>();
        _shopping.Setup(repository => repository.FindCartAsync(_owner.Id, CancellationToken.None)).ReturnsAsync(cart);

        var item = await _scope.Get<ICartApplicationService>().AddAsync(_owner.Id, new(variant.Id));

        Assert.Equal(existing.Id, item.Id);
        Assert.Equal(3, item.Quantity);
        Assert.Equal(3, Assert.Single(cart.Items).Quantity.Value);
        _shopping.Verify(repository => repository.Add(It.IsAny<CartItem>()), Times.Never());
    }

    [Fact]
    public async Task AddToCart_InsufficientStock_LeavesTheExistingLineIntact()
    {
        var variant = DomainSamples.CreateVariant();
        var cart = new Cart(_owner);
        cart.AddItem(_owner, variant, new Quantity(2));
        SetUpVariant(variant);
        SetUpOwnerAction<CartItemModel>();
        _shopping.Setup(repository => repository.FindCartAsync(_owner.Id, CancellationToken.None)).ReturnsAsync(cart);

        var failure = await Assert.ThrowsAsync<InsufficientStockException>(() =>
            _scope.Get<ICartApplicationService>().AddAsync(_owner.Id, new(variant.Id, 2)));

        Assert.Equal(4, failure.RequestedQuantity);
        Assert.Equal(2, Assert.Single(cart.Items).Quantity.Value);
        _shopping.Verify(repository => repository.Add(It.IsAny<CartItem>()), Times.Never());
    }

    [Fact]
    public async Task AddToCart_UnknownVariant_FailsBeforeLoadingTheCart()
    {
        var variantId = Guid.NewGuid();
        SetUpOwnerAction<CartItemModel>();
        _catalog.Setup(repository => repository.FindVariantAsync(variantId, CancellationToken.None))
            .ReturnsAsync((ProductVariant?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _scope.Get<ICartApplicationService>().AddAsync(_owner.Id, new(variantId)));

        _shopping.Verify(repository => repository.FindCartAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact]
    public async Task AddToWishlist_ExistingVariant_ReturnsTheSameItemWithoutSavingADuplicate()
    {
        var variant = DomainSamples.CreateVariant();
        var wishlist = new Wishlist(_owner);
        var existing = wishlist.AddItem(_owner, variant);
        SetUpVariant(variant);
        SetUpOwnerAction<WishlistItemModel>();
        _shopping.Setup(repository => repository.FindWishlistAsync(_owner.Id, CancellationToken.None)).ReturnsAsync(wishlist);

        var item = await _scope.Get<IWishlistApplicationService>().AddAsync(_owner.Id, new(variant.Id));

        Assert.Equal(existing.Id, item.Id);
        Assert.Equal(variant.Id, item.Variant.Id);
        Assert.Single(wishlist.Items);
        _shopping.Verify(repository => repository.Add(It.IsAny<WishlistItem>()), Times.Never());
    }

    [Fact]
    public async Task AddToWishlist_InactiveProduct_RejectsTheNewItem()
    {
        var product = DomainSamples.CreateProduct(isActive: false);
        var variant = new ProductVariant(product, new Size(42.5f), new Color("Black"), new Sku("RUN-425"), new StockQuantity(3));
        var wishlist = new Wishlist(_owner);
        SetUpVariant(variant);
        SetUpOwnerAction<WishlistItemModel>();
        _shopping.Setup(repository => repository.FindWishlistAsync(_owner.Id, CancellationToken.None)).ReturnsAsync(wishlist);

        await Assert.ThrowsAsync<ProductNotActiveException>(() =>
            _scope.Get<IWishlistApplicationService>().AddAsync(_owner.Id, new(variant.Id)));

        Assert.Empty(wishlist.Items);
        _shopping.Verify(repository => repository.Add(It.IsAny<WishlistItem>()), Times.Never());
    }

    private void SetUpVariant(ProductVariant variant)
        => _catalog.Setup(repository => repository.FindVariantAsync(variant.Id, CancellationToken.None)).ReturnsAsync(variant);

    private void SetUpOwnerAction<TResult>()
        => _shopping.Setup(repository => repository.ChangeAsync(_owner.Id,
                It.IsAny<Func<User, CancellationToken, Task<TResult>>>(), CancellationToken.None))
            .Returns((Guid _, Func<User, CancellationToken, Task<TResult>> change, CancellationToken token)
                => change(_owner, token));

    public void Dispose() => _scope.Dispose();
}
