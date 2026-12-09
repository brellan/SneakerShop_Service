using Microsoft.Extensions.DependencyInjection;
using SneakerShop.Application.Services.Abstractions;
using SneakerShop.Application.Services.Mapping;

namespace SneakerShop.Application.Services;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddSneakerShopApplication(
        this IServiceCollection services, string? mapperLicenseKey = null, params Type[] additionalProfileMarkers)
    {
        services.AddAutoMapper(config => config.LicenseKey = mapperLicenseKey, [typeof(ApplicationProfile), .. additionalProfileMarkers]);
        services.AddScoped<ICatalogApplicationService, CatalogApplicationService>();
        services.AddScoped<IUserApplicationService, UserApplicationService>();
        services.AddScoped<ICartApplicationService, CartApplicationService>();
        services.AddScoped<IWishlistApplicationService, WishlistApplicationService>();
        return services;
    }
}
