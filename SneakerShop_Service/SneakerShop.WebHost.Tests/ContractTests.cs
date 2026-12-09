using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using SneakerShop.Application.Models;
using SneakerShop.Application.Services;
using SneakerShop.Domain.Enums;
using SneakerShop.WebHost.Mapping;
using SneakerShop.WebHost.Requests;
using SneakerShop.WebHost.Validation;
using Xunit;

namespace SneakerShop.WebHost.Tests;

public sealed class ContractTests
{
    [Fact]
    public void AutoMapperRegistersBothLayersAndMapsValidatedProductInput()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSneakerShopApplication(additionalProfileMarkers: [typeof(PresentationProfile)]);
        using var provider = services.BuildServiceProvider();
        var mapper = provider.GetRequiredService<IMapper>();
        mapper.ConfigurationProvider.AssertConfigurationIsValid();

        var brandId = Guid.NewGuid();
        var request = new CreateProductRequest(brandId, "Road Runner", "Running shoes", 6990m,
            Currency.RUB, "https://example.com/main.jpg");

        Assert.True(new CreateProductRequestValidator().Validate(request).IsValid);
        var model = mapper.Map<CreateProductModel>(request);
        Assert.Equal(new CreateProductModel(brandId, "Road Runner", "Running shoes", 6990m,
            Currency.RUB, "https://example.com/main.jpg"), model);
    }

    [Fact]
    public void VariantValidatorRejectsMissingStockAndAnInvalidAdditionalImage()
    {
        var request = new CreateProductVariantRequest(42, "Black", "RUN-42", null, ["not-a-url"]);
        var errors = new CreateProductVariantRequestValidator().Validate(request).Errors;

        Assert.Contains(errors, error => error.PropertyName == nameof(request.QuantityInStock));
        Assert.Contains(errors, error => error.PropertyName == $"{nameof(request.AdditionalImages)}[0]");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void CartValidatorRejectsOutOfRangeQuantities(int quantity)
    {
        var request = new AddCartItemRequest(Guid.NewGuid(), quantity);
        var error = Assert.Single(new AddCartItemRequestValidator().Validate(request).Errors);

        Assert.Equal(nameof(request.Quantity), error.PropertyName);
    }
}
