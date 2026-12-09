using AutoMapper;
using SneakerShop.Application.Models;
using SneakerShop.Application.Services.Abstractions;
using SneakerShop.Domain.Entities;
using SneakerShop.Domain.Exceptions;
using SneakerShop.Domain.Repositories.Abstractions;
using SneakerShop.ValueObjects;

namespace SneakerShop.Application.Services;

internal sealed class CatalogApplicationService(ICatalogRepository repository, IMapper mapper) : ICatalogApplicationService
{
    public async Task<IReadOnlyList<ProductSummaryModel>> ListAsync(
        CatalogFilterModel filter, CancellationToken cancellationToken)
    {
        if (filter.MinPrice > filter.MaxPrice)
            throw new InvalidPriceRangeException(filter.MinPrice!.Value, filter.MaxPrice!.Value);

        ArgumentOutOfRangeException.ThrowIfNegative(filter.MinPrice.GetValueOrDefault(), nameof(filter.MinPrice));
        ArgumentOutOfRangeException.ThrowIfNegative(filter.MaxPrice.GetValueOrDefault(), nameof(filter.MaxPrice));
        if (filter.Size is float size && !float.IsFinite(size))
            throw new ArgumentOutOfRangeException(nameof(filter.Size));

        var requestedSize = filter.Size is float value ? mapper.Map<Size>(value) : null;
        var products = await repository.ListActiveAsync(
            filter.BrandId, requestedSize, filter.MinPrice, filter.MaxPrice, filter.Currency, cancellationToken);
        return mapper.Map<ProductSummaryModel[]>(products);
    }

    public async Task<ProductModel?> GetAsync(Guid productId, CancellationToken cancellationToken)
    {
        var product = await repository.FindActiveProductAsync(productId, cancellationToken);
        return product is null ? null : mapper.Map<ProductModel>(product);
    }

    public async Task<BrandModel> CreateBrandAsync(CreateBrandModel model, CancellationToken cancellationToken)
    {
        var brand = mapper.Map<Brand>(model);
        await repository.AddAsync(brand, cancellationToken);
        return mapper.Map<BrandModel>(brand);
    }

    public async Task<ProductModel> CreateProductAsync(CreateProductModel model, CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(model.Currency))
            throw new ArgumentOutOfRangeException(nameof(model.Currency));

        const decimal maximumPrice = 9_999_999_999_999_999.99m;
        if (model.BasePrice > maximumPrice || decimal.Round(model.BasePrice, 2) != model.BasePrice)
            throw new ArgumentOutOfRangeException(nameof(model.BasePrice), "Price must fit the catalog's 18-digit precision and use at most two decimal places.");

        var brand = await repository.FindBrandAsync(model.BrandId, cancellationToken)
            ?? throw new KeyNotFoundException($"Brand {model.BrandId} was not found.");
        var product = brand.AddProduct(
            mapper.Map<ProductName>(model.Name), mapper.Map<Description>(model.Description),
            mapper.Map<Price>(model.BasePrice), model.Currency, mapper.Map<ImageUrl>(model.MainImageUrl));
        await repository.AddAsync(product, cancellationToken);
        return mapper.Map<ProductModel>(product);
    }

    public async Task<ProductVariantModel> CreateVariantAsync(CreateProductVariantModel model, CancellationToken cancellationToken)
    {
        if (!float.IsFinite(model.Size))
            throw new ArgumentOutOfRangeException(nameof(model.Size));

        var product = await repository.FindProductAsync(model.ProductId, cancellationToken)
            ?? throw new KeyNotFoundException($"Product {model.ProductId} was not found.");
        var variant = product.AddVariant(
            mapper.Map<Size>(model.Size), mapper.Map<Color>(model.Color), mapper.Map<Sku>(model.Sku),
            mapper.Map<StockQuantity>(model.QuantityInStock), model.AdditionalImages?.ToList());
        await repository.AddAsync(variant, cancellationToken);
        return mapper.Map<ProductVariantModel>(variant);
    }
}
