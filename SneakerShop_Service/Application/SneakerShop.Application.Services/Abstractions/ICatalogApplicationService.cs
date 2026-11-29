using SneakerShop.Application.Models;

namespace SneakerShop.Application.Services.Abstractions;

public interface ICatalogApplicationService
{
    Task<IReadOnlyList<ProductSummaryModel>> ListAsync(CatalogFilterModel filter, CancellationToken cancellationToken = default);
    Task<ProductModel?> GetAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<BrandModel> CreateBrandAsync(CreateBrandModel model, CancellationToken cancellationToken = default);
    Task<ProductModel> CreateProductAsync(CreateProductModel model, CancellationToken cancellationToken = default);
    Task<ProductVariantModel> CreateVariantAsync(CreateProductVariantModel model, CancellationToken cancellationToken = default);
}
