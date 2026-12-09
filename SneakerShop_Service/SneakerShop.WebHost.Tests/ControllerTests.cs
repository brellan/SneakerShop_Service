using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using SneakerShop.Application.Models;
using SneakerShop.Application.Services;
using SneakerShop.Application.Services.Abstractions;
using SneakerShop.Domain.Enums;
using SneakerShop.WebHost.Controllers;
using SneakerShop.WebHost.Mapping;
using SneakerShop.WebHost.Requests;
using SneakerShop.WebHost.Responses;
using Xunit;

namespace SneakerShop.WebHost.Tests;

public sealed class ControllerTests : IDisposable
{
    private readonly ServiceProvider _services = new ServiceCollection()
        .AddLogging()
        .AddSneakerShopApplication(additionalProfileMarkers: [typeof(PresentationProfile)])
        .BuildServiceProvider();

    private IMapper Mapper => _services.GetRequiredService<IMapper>();

    [Fact]
    public async Task GetProduct_UnknownId_ReturnsNotFound()
    {
        var productId = Guid.NewGuid();
        var catalog = new Mock<ICatalogApplicationService>(MockBehavior.Strict);
        catalog.Setup(service => service.GetAsync(productId, CancellationToken.None)).ReturnsAsync((ProductModel?)null);
        var controller = new ProductsController(catalog.Object, Mapper);

        var result = await controller.GetById(productId, CancellationToken.None);

        Assert.IsType<NotFoundResult>(result.Result);
        catalog.Verify(service => service.GetAsync(productId, CancellationToken.None), Times.Once());
    }

    [Fact]
    public async Task CreateProduct_ValidRequest_DelegatesWithMappedInputAndReturnsCreated()
    {
        var brand = new BrandModel(Guid.NewGuid(), "Running", "https://example.com/logo.jpg", "Running shoes");
        const string photo = "https://example.com/main.jpg";
        var request = new CreateProductRequest(brand.Id, "Runner", "Running shoes", 6990m, Currency.RUB, photo);
        var expected = new CreateProductModel(brand.Id, "Runner", "Running shoes", 6990m, Currency.RUB, photo);
        var stored = new ProductModel(Guid.NewGuid(), brand, "Runner", "Running shoes", 6990m, Currency.RUB, photo, []);
        var catalog = new Mock<ICatalogApplicationService>(MockBehavior.Strict);
        catalog.Setup(service => service.CreateProductAsync(expected, CancellationToken.None)).ReturnsAsync(stored);
        var controller = new ProductsController(catalog.Object, Mapper);

        var result = await controller.Create(request, CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(ProductsController.GetById), created.ActionName);
        Assert.Equal(stored.Id, Assert.IsType<Guid>(created.RouteValues?["productId"]));
        var response = Assert.IsType<ProductResponse>(created.Value);
        Assert.Equal(stored.Id, response.Id);
        Assert.Equal(brand.Id, response.Brand.Id);
        catalog.Verify(service => service.CreateProductAsync(expected, CancellationToken.None), Times.Once());
    }

    [Fact]
    public async Task AddToCart_ValidRequest_PassesTheRouteUserAndReturnsMappedItem()
    {
        var userId = Guid.NewGuid();
        var variantId = Guid.NewGuid();
        var item = new CartItemModel(Guid.NewGuid(), Guid.NewGuid(), variantId, "Runner", 42.5f, "Black",
            6990m, Currency.RUB, 2, 13980m);
        var expected = new CreateCartItemModel(variantId, 2);
        var cart = new Mock<ICartApplicationService>(MockBehavior.Strict);
        cart.Setup(service => service.AddAsync(userId, expected, CancellationToken.None)).ReturnsAsync(item);
        var controller = new CartController(cart.Object, Mapper);

        var result = await controller.Add(userId, new AddCartItemRequest(variantId, 2), CancellationToken.None);

        var response = Assert.IsType<CartItemResponse>(Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal(item.Id, response.Id);
        Assert.Equal(13980m, response.TotalPrice);
        cart.Verify(service => service.AddAsync(userId, expected, CancellationToken.None), Times.Once());
    }

    [Fact]
    public async Task ClearWishlist_ExistingUser_DelegatesAndReturnsNoContent()
    {
        var userId = Guid.NewGuid();
        var wishlist = new Mock<IWishlistApplicationService>(MockBehavior.Strict);
        wishlist.Setup(service => service.ClearAsync(userId, CancellationToken.None)).Returns(Task.CompletedTask);
        var controller = new WishlistController(wishlist.Object, Mapper);

        Assert.IsType<NoContentResult>(await controller.Clear(userId, CancellationToken.None));
        wishlist.Verify(service => service.ClearAsync(userId, CancellationToken.None), Times.Once());
    }

    public void Dispose() => _services.Dispose();
}
