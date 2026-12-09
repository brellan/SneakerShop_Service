using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SneakerShop.Application.Models;
using SneakerShop.Application.Services;
using SneakerShop.Application.Services.Abstractions;
using SneakerShop.Core.Tests.TestSupport;
using SneakerShop.Domain.Entities;
using SneakerShop.Domain.Enums;
using SneakerShop.Domain.Exceptions;
using SneakerShop.Infrastructure.EntityFramework;
using SneakerShop.Infrastructure.EntityFramework.RepositoriesEF;
using SneakerShop.ValueObjects;
using Xunit;

namespace SneakerShop.Core.Tests.Application;

[Trait("Category", "PostgreSql")]
public sealed class ShoppingUseCaseTests
{
    [PostgreSqlFact]
    public async Task ConcurrentAddsCreateOneCartAndKeepAllQuantitiesForALegacyUser()
    {
        await using var database = await PostgreSqlDatabase.CreateAsync();
        await using var provider = BuildServices(database);
        var userId = await AddLegacyUserAsync(database);
        var variantId = await InScopeAsync(provider, services => CreateVariantAsync(services));

        var added = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ =>
            InScopeAsync(provider, services => services.GetRequiredService<ICartApplicationService>().AddAsync(userId, new(variantId)))));

        Assert.All(added, item => Assert.Equal(added[0].Id, item.Id));
        var saved = Assert.IsType<CartModel>(await InScopeAsync(provider,
            services => services.GetRequiredService<ICartApplicationService>().GetAsync(userId)));
        var line = Assert.Single(saved.Items);
        Assert.Equal(3, line.Quantity);
        Assert.Equal(variantId, line.VariantId);
        await using var stored = database.OpenContext();
        Assert.Equal(1, await stored.Carts.CountAsync());
    }

    [PostgreSqlFact]
    public async Task CartMutationUsesChangesMadeInAnotherScopeAndPreservesStockAfterRejection()
    {
        await using var database = await PostgreSqlDatabase.CreateAsync();
        await using var provider = BuildServices(database);
        await using var scope = provider.CreateAsyncScope();
        var user = await scope.ServiceProvider.GetRequiredService<IUserApplicationService>().CreateAsync(new("Runner"));
        var variantId = await CreateVariantAsync(scope.ServiceProvider);
        var cart = scope.ServiceProvider.GetRequiredService<ICartApplicationService>();
        await cart.AddAsync(user.Id, new(variantId));
        var initial = Assert.IsType<CartModel>(await cart.GetAsync(user.Id));
        Assert.Equal(1, Assert.Single(initial.Items).Quantity);

        await InScopeAsync(provider,
            services => services.GetRequiredService<ICartApplicationService>().AddAsync(user.Id, new(variantId)));

        Assert.Equal(3, (await cart.AddAsync(user.Id, new(variantId))).Quantity);
        var failure = await Assert.ThrowsAsync<InsufficientStockException>(() => cart.AddAsync(user.Id, new(variantId)));
        Assert.Equal(4, failure.RequestedQuantity);
        var saved = Assert.IsType<CartModel>(await InScopeAsync(provider,
            services => services.GetRequiredService<ICartApplicationService>().GetAsync(user.Id)));
        Assert.Equal(3, Assert.Single(saved.Items).Quantity);
    }

    [PostgreSqlFact]
    public async Task ConcurrentWishlistRetriesCreateOneEntryForALegacyUser()
    {
        await using var database = await PostgreSqlDatabase.CreateAsync();
        await using var provider = BuildServices(database);
        var userId = await AddLegacyUserAsync(database);
        var variantId = await InScopeAsync(provider, services => CreateVariantAsync(services));

        var added = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ =>
            InScopeAsync(provider, services => services.GetRequiredService<IWishlistApplicationService>().AddAsync(userId, new(variantId)))));

        Assert.All(added, item => Assert.Equal(added[0].Id, item.Id));
        var saved = Assert.IsType<WishlistModel>(await InScopeAsync(provider,
            services => services.GetRequiredService<IWishlistApplicationService>().GetAsync(userId)));
        Assert.Equal(variantId, Assert.Single(saved.Items).Variant.Id);
        await using var stored = database.OpenContext();
        Assert.Equal(1, await stored.Wishlists.CountAsync());
    }

    [PostgreSqlFact]
    public async Task CartCalculatesSeparateTotalsForEachCurrency()
    {
        await using var database = await PostgreSqlDatabase.CreateAsync();
        await using var provider = BuildServices(database);
        await using var scope = provider.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var user = await services.GetRequiredService<IUserApplicationService>().CreateAsync(new("Runner"));
        var rub = await CreateVariantAsync(services);
        var usd = await CreateVariantAsync(services, Currency.USD, 69.95m);
        var cart = services.GetRequiredService<ICartApplicationService>();

        await cart.AddAsync(user.Id, new(rub, 2));
        await cart.AddAsync(user.Id, new(usd));

        var saved = Assert.IsType<CartModel>(await InScopeAsync(provider,
            another => another.GetRequiredService<ICartApplicationService>().GetAsync(user.Id)));
        Assert.Equal(2, saved.Totals.Count);
        Assert.Contains(new CartTotalModel(Currency.RUB, 13980m), saved.Totals);
        Assert.Contains(new CartTotalModel(Currency.USD, 69.95m), saved.Totals);
    }

    private static ServiceProvider BuildServices(PostgreSqlDatabase database)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(database.ConnectionString));
        services.AddShoppingRepositories();
        services.AddSneakerShopApplication();
        return services.BuildServiceProvider(validateScopes: true);
    }

    private static async Task<T> InScopeAsync<T>(IServiceProvider provider, Func<IServiceProvider, Task<T>> useCase)
    {
        await using var scope = provider.CreateAsyncScope();
        return await useCase(scope.ServiceProvider);
    }

    private static async Task<Guid> AddLegacyUserAsync(PostgreSqlDatabase database)
    {
        await using var context = database.OpenContext();
        var user = new User(new Nickname("Legacy"));
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user.Id;
    }

    private static async Task<Guid> CreateVariantAsync(IServiceProvider services, Currency currency = Currency.RUB, decimal price = 6990m)
    {
        var catalog = services.GetRequiredService<ICatalogApplicationService>();
        var brand = await catalog.CreateBrandAsync(new("Running", "https://example.com/logo.jpg", "Running shoes"));
        var product = await catalog.CreateProductAsync(new(brand.Id, "Runner", "Running shoes", price, currency,
            "https://example.com/main.jpg"));
        var variant = await catalog.CreateVariantAsync(new(product.Id, 42.5f, "Black", $"RUN-425-{currency}", 3));
        return variant.Id;
    }
}
