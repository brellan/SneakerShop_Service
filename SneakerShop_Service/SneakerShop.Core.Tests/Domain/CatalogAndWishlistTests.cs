using SneakerShop.Core.Tests.TestSupport;
using SneakerShop.Domain.Entities;
using SneakerShop.Domain.Exceptions;
using SneakerShop.ValueObjects;
using Xunit;

namespace SneakerShop.Core.Tests.Domain;

public sealed class CatalogAndWishlistTests
{
    [Fact]
    public void InactiveProductsRejectNewVariants()
    {
        var product = DomainSamples.CreateProduct(isActive: false);

        Assert.Throws<ProductNotActiveException>(() =>
            product.AddVariant(new Size(42), new Color("Black"), new Sku("RUN-42"), new StockQuantity(1)));

        Assert.Empty(product.Variants);
    }

    [Fact]
    public void StockRemovalCanExhaustTheStockButCannotMakeItNegative()
    {
        var variant = DomainSamples.CreateVariant();

        Assert.Throws<InsufficientStockException>(() => variant.RemoveStock(new StockQuantity(4)));
        Assert.Equal(3, variant.QuantityInStock.Value);

        Assert.True(variant.RemoveStock(new StockQuantity(3)));
        Assert.Equal(0, variant.QuantityInStock.Value);
    }

    [Fact]
    public void WishlistKeepsOneEntryPerVariantAndSignalsMissingItems()
    {
        var owner = new User(new Nickname("Runner"));
        var wishlist = new Wishlist(owner);
        var variant = DomainSamples.CreateVariant();

        var first = wishlist.AddItem(owner, variant);
        Assert.Same(first, wishlist.AddItem(owner, variant));
        Assert.Single(wishlist.Items);
        Assert.True(wishlist.ContainsVariant(owner, variant.Id));

        wishlist.RemoveItem(owner, first.Id);
        Assert.False(wishlist.ContainsVariant(owner, variant.Id));
        Assert.Throws<WishlistItemNotFoundException>(() => wishlist.RemoveItem(owner, first.Id));
    }

    [Fact]
    public void WishlistCannotBeClearedByAnotherUser()
    {
        var owner = new User(new Nickname("Runner"));
        var anotherUser = new User(new Nickname("Visitor"));
        var wishlist = new Wishlist(owner);
        wishlist.AddItem(owner, DomainSamples.CreateVariant());

        Assert.Throws<InvalidOperationException>(() => wishlist.Clear(anotherUser));

        Assert.Single(wishlist.Items);
    }
}
