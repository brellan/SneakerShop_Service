using SneakerShop.Core.Tests.TestSupport;
using SneakerShop.Domain.Entities;
using SneakerShop.Domain.Exceptions;
using SneakerShop.ValueObjects;
using Xunit;

namespace SneakerShop.Core.Tests.Domain;

public sealed class CartTests
{
    [Fact]
    public void AddingTheSameVariantMergesQuantitiesAndRecalculatesTheTotal()
    {
        var user = new User(new Nickname("Runner"));
        var cart = new Cart(user);
        var variant = DomainSamples.CreateVariant();

        var first = cart.AddItem(user, variant, new Quantity(2));
        var second = cart.AddItem(user, variant);

        Assert.Same(first, second);
        Assert.Equal(3, Assert.Single(cart.Items).Quantity.Value);
        Assert.Equal(209.85m, cart.TotalPrice.Value);
    }

    [Fact]
    public void AnAdditionBeyondStockLeavesTheExistingLineIntact()
    {
        var user = new User(new Nickname("Runner"));
        var cart = new Cart(user);
        var variant = DomainSamples.CreateVariant();
        cart.AddItem(user, variant, new Quantity(2));

        var failure = Assert.Throws<InsufficientStockException>(() => cart.AddItem(user, variant, new Quantity(2)));

        Assert.Equal(4, failure.RequestedQuantity);
        Assert.Equal(2, Assert.Single(cart.Items).Quantity.Value);
    }

    [Fact]
    public void UpdatingQuantityChangesTheTotalAndRemovalEmptiesTheCart()
    {
        var user = new User(new Nickname("Runner"));
        var cart = new Cart(user);
        var item = cart.AddItem(user, DomainSamples.CreateVariant());

        cart.UpdateItemQuantity(user, item.Id, new Quantity(3));
        Assert.Equal(209.85m, cart.TotalPrice.Value);
        cart.RemoveItem(user, item.Id);

        Assert.Empty(cart.Items);
        Assert.Equal(0m, cart.TotalPrice.Value);
        Assert.Throws<CartItemNotFoundException>(() => cart.RemoveItem(user, item.Id));
    }

    [Fact]
    public void ACartCannotBeClearedByAnotherUser()
    {
        var owner = new User(new Nickname("Runner"));
        var anotherUser = new User(new Nickname("Visitor"));
        var cart = new Cart(owner);
        cart.AddItem(owner, DomainSamples.CreateVariant());

        Assert.Throws<AnotherUserEditCartException>(() => cart.Clear(anotherUser));

        Assert.Single(cart.Items);
    }
}
