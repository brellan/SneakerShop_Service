using Microsoft.EntityFrameworkCore;
using SneakerShop.Domain.Entities;
using SneakerShop.Domain.Enums;
using SneakerShop.Domain.Repositories.Abstractions;
using SneakerShop.ValueObjects;

namespace SneakerShop.Infrastructure.EntityFramework.RepositoriesEF;

internal sealed class CatalogRepository(ApplicationDbContext context) : ICatalogRepository
{
    public async Task<IReadOnlyList<Product>> ListActiveAsync(
        Guid? brandId, Size? size, decimal? minPrice, decimal? maxPrice, Currency? currency,
        CancellationToken cancellationToken)
    {
        if (maxPrice == 0)
            return [];

        var query = context.Products.AsNoTracking().Where(product => product.IsActive);
        if (brandId is Guid brand)
            query = query.Where(product => EF.Property<Guid>(product, "BrandId") == brand);

        if (size is not null)
        {
            var zeroStock = new StockQuantity(0);
            query = query.Where(product => product.Variants.Any(variant =>
                variant.Size.Equals(size) && variant.QuantityInStock > zeroStock));
        }

        if (minPrice is > 0)
        {
            var minimum = new Price(minPrice.Value);
            query = query.Where(product => product.BasePrice >= minimum);
        }

        if (maxPrice is > 0)
        {
            var maximum = new Price(maxPrice.Value);
            query = query.Where(product => product.BasePrice <= maximum);
        }

        if (currency is not null)
            query = query.Where(product => product.Currency == currency);

        return await query.Include(product => product.Brand).OrderBy(product => product.Id).ToListAsync(cancellationToken);
    }

    public Task<Product?> FindActiveProductAsync(Guid id, CancellationToken cancellationToken)
        => context.Products.AsNoTracking()
            .Include(product => product.Brand)
            .Include(product => product.Variants)
            .SingleOrDefaultAsync(product => product.Id == id && product.IsActive, cancellationToken);

    public Task<Brand?> FindBrandAsync(Guid id, CancellationToken cancellationToken)
        => context.Brands.SingleOrDefaultAsync(brand => brand.Id == id, cancellationToken);

    public Task<Product?> FindProductAsync(Guid id, CancellationToken cancellationToken)
        => context.Products.SingleOrDefaultAsync(product => product.Id == id, cancellationToken);

    public Task<ProductVariant?> FindVariantAsync(Guid id, CancellationToken cancellationToken)
        => context.Variants
            .Include(variant => variant.Product).ThenInclude(product => product.Brand)
            .SingleOrDefaultAsync(variant => variant.Id == id, cancellationToken);

    public Task AddAsync(Brand brand, CancellationToken cancellationToken) => SaveNewAsync(brand, cancellationToken);
    public Task AddAsync(Product product, CancellationToken cancellationToken) => SaveNewAsync(product, cancellationToken);
    public Task AddAsync(ProductVariant variant, CancellationToken cancellationToken) => SaveNewAsync(variant, cancellationToken);

    private async Task SaveNewAsync<TEntity>(TEntity entity, CancellationToken cancellationToken) where TEntity : class
    {
        context.Add(entity);
        await context.SaveChangesAsync(cancellationToken);
    }
}
