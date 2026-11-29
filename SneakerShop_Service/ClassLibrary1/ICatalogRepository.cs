using SneakerShop.Domain.Entities;
using SneakerShop.Domain.Enums;
using SneakerShop.ValueObjects;

namespace SneakerShop.Domain.Repositories.Abstractions;

public interface ICatalogRepository
{
    Task<IReadOnlyList<Product>> ListActiveAsync(
        Guid? brandId, Size? size, decimal? minPrice, decimal? maxPrice, Currency? currency,
        CancellationToken cancellationToken);

    Task<Product?> FindActiveProductAsync(Guid id, CancellationToken cancellationToken);
    Task<Brand?> FindBrandAsync(Guid id, CancellationToken cancellationToken);
    Task<Product?> FindProductAsync(Guid id, CancellationToken cancellationToken);
    Task<ProductVariant?> FindVariantAsync(Guid id, CancellationToken cancellationToken);
    Task AddAsync(Brand brand, CancellationToken cancellationToken);
    Task AddAsync(Product product, CancellationToken cancellationToken);
    Task AddAsync(ProductVariant variant, CancellationToken cancellationToken);
}
