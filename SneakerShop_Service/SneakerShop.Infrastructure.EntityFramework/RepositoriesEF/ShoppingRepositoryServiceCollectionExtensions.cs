using Microsoft.Extensions.DependencyInjection;
using SneakerShop.Domain.Repositories.Abstractions;

namespace SneakerShop.Infrastructure.EntityFramework.RepositoriesEF;

public static class ShoppingRepositoryServiceCollectionExtensions
{
    public static IServiceCollection AddShoppingRepositories(this IServiceCollection services)
    {
        services.AddScoped<ICatalogRepository, CatalogRepository>();
        services.AddScoped<IShoppingRepository, ShoppingRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        return services;
    }
}
