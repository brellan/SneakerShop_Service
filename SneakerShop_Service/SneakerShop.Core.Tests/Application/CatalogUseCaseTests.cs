using Microsoft.Extensions.DependencyInjection;
using Moq;
using SneakerShop.Application.Services.Abstractions;
using SneakerShop.Core.Tests.TestSupport;
using SneakerShop.Domain.Entities;
using SneakerShop.Domain.Enums;
using SneakerShop.Domain.Exceptions;
using SneakerShop.Domain.Repositories.Abstractions;
using SneakerShop.ValueObjects;
using Xunit;

namespace SneakerShop.Core.Tests.Application;

public sealed class CatalogUseCaseTests : IDisposable
{
    private readonly Mock<ICatalogRepository> _repository = new(MockBehavior.Strict);
    private readonly ApplicationTestScope _scope;
    private readonly ICatalogApplicationService _sut;

    public CatalogUseCaseTests()
    {
        _scope = new ApplicationTestScope(services => services.AddSingleton(_repository.Object));
        _sut = _scope.Get<ICatalogApplicationService>();
    }

    [Fact]
    public async Task ListAsync_InvertedPriceRange_RejectsBeforeLookingUpProducts()
    {
        var failure = await Assert.ThrowsAsync<InvalidPriceRangeException>(() => _sut.ListAsync(new(MinPrice: 100, MaxPrice: 50)));

        Assert.Equal(100m, failure.MinPrice);
        Assert.Equal(50m, failure.MaxPrice);
        _repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public async Task ListAsync_NonFiniteSize_RejectsBeforeLookingUpProducts(float size)
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>("Size", () => _sut.ListAsync(new(Size: size)));
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ListAsync_ValidFilters_PassesThemToRepositoryAndMapsProduct()
    {
        var product = DomainSamples.CreateProduct();
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        _repository.Setup(repository => repository.ListActiveAsync(product.Brand.Id,
                It.Is<Size?>(size => size != null && size.Value == 42.5f), 60m, 70m, Currency.USD, token))
            .ReturnsAsync(new[] { product });

        var summary = Assert.Single(await _sut.ListAsync(new(product.Brand.Id, 42.5f, 60m, 70m, Currency.USD), token));

        Assert.Equal(product.Id, summary.Id);
        Assert.Equal(product.Brand.Id, summary.BrandId);
        Assert.Equal("Running", summary.BrandName);
        Assert.Equal(69.95m, summary.BasePrice);
        _repository.Verify(repository => repository.ListActiveAsync(product.Brand.Id,
            It.Is<Size?>(size => size != null && size.Value == 42.5f), 60m, 70m, Currency.USD, token), Times.Once());
    }

    [Fact]
    public async Task CreateProductAsync_AmountCannotBeStoredExactly_RejectsBeforeLookingUpBrand()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>("BasePrice", () => _sut.CreateProductAsync(
            new(Guid.NewGuid(), "Runner", "Running shoes", 0.001m, Currency.RUB, "https://example.com/main.jpg")));
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CreateProductAsync_UndefinedCurrency_RejectsBeforeLookingUpBrand()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>("Currency", () => _sut.CreateProductAsync(
            new(Guid.NewGuid(), "Runner", "Running shoes", 69.95m, (Currency)100, "https://example.com/main.jpg")));
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CreateProductAsync_KnownBrand_SavesProductWithThatBrand()
    {
        var brand = DomainSamples.CreateBrand();
        _repository.Setup(repository => repository.FindBrandAsync(brand.Id, CancellationToken.None)).ReturnsAsync(brand);
        _repository.Setup(repository => repository.AddAsync(It.IsAny<Product>(), CancellationToken.None))
            .Returns(Task.CompletedTask);

        var created = await _sut.CreateProductAsync(
            new(brand.Id, "Runner", "Running shoes", 69.95m, Currency.USD, "https://example.com/main.jpg"));

        Assert.Equal(brand.Id, created.Brand.Id);
        Assert.Equal("Runner", created.Name);
        _repository.Verify(repository => repository.AddAsync(It.Is<Product>(product => product.Id == created.Id &&
            product.Brand == brand && product.BasePrice.Value == 69.95m && product.Currency == Currency.USD),
            CancellationToken.None), Times.Once());
    }

    [Fact]
    public async Task CreateProductAsync_UnknownBrand_DoesNotSaveAProduct()
    {
        var brandId = Guid.NewGuid();
        _repository.Setup(repository => repository.FindBrandAsync(brandId, CancellationToken.None))
            .ReturnsAsync((Brand?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.CreateProductAsync(
            new(brandId, "Runner", "Running shoes", 69.95m, Currency.USD, "https://example.com/main.jpg")));

        _repository.Verify(repository => repository.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact]
    public async Task CreateVariantAsync_InactiveProduct_DoesNotSaveAVariant()
    {
        var product = DomainSamples.CreateProduct(isActive: false);
        _repository.Setup(repository => repository.FindProductAsync(product.Id, CancellationToken.None)).ReturnsAsync(product);

        await Assert.ThrowsAsync<ProductNotActiveException>(() => _sut.CreateVariantAsync(
            new(product.Id, 42.5f, "Black", "RUN-425", 3)));

        _repository.Verify(repository => repository.AddAsync(It.IsAny<ProductVariant>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    public void Dispose() => _scope.Dispose();
}
