using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SneakerShop.Core.Tests.TestSupport;
using SneakerShop.Domain.Entities;
using SneakerShop.Domain.Enums;
using SneakerShop.Domain.Repositories.Abstractions;
using SneakerShop.Infrastructure.EntityFramework;
using SneakerShop.Infrastructure.EntityFramework.RepositoriesEF;
using SneakerShop.ValueObjects;
using Xunit;

namespace SneakerShop.Core.Tests.Infrastructure;

[Trait("Category", "PostgreSql")]
public sealed class RepositoryTests
{
    [PostgreSqlFact]
    public async Task CatalogFiltersAreTranslatedToPostgreSqlAndExcludeInactiveOrUnavailableProducts()
    {
        await using var database = await PostgreSqlDatabase.CreateAsync();
        var brand = DomainSamples.CreateBrand();
        var match = CreateProduct(brand, Currency.USD);
        match.AddVariant(new Size(42.5f), new Color("Black"), new Sku("IN-STOCK"), new StockQuantity(2));
        var outOfStock = CreateProduct(brand, Currency.USD);
        outOfStock.AddVariant(new Size(42.5f), new Color("Black"), new Sku("SOLD-OUT"), new StockQuantity(0));
        var otherCurrency = CreateProduct(brand, Currency.RUB);
        otherCurrency.AddVariant(new Size(42.5f), new Color("Black"), new Sku("OTHER-CURRENCY"), new StockQuantity(2));
        var inactive = CreateProduct(brand, Currency.USD, isActive: false);
        var inactiveVariant = new ProductVariant(inactive, new Size(42.5f), new Color("Black"), new Sku("INACTIVE"), new StockQuantity(2));

        await using (var setup = database.OpenContext())
        {
            setup.AddRange(match, outOfStock, otherCurrency, inactiveVariant);
            await setup.SaveChangesAsync();
        }

        await using var provider = BuildRepositoryServices(database);
        await using var scope = provider.CreateAsyncScope();
        var catalog = scope.ServiceProvider.GetRequiredService<ICatalogRepository>();
        var found = await catalog.ListActiveAsync(brand.Id, new Size(42.5f), 69.95m, 69.95m, Currency.USD, CancellationToken.None);

        Assert.Equal(match.Id, Assert.Single(found).Id);
        Assert.Null(await catalog.FindActiveProductAsync(inactive.Id, CancellationToken.None));
        Assert.Empty(await catalog.ListActiveAsync(brand.Id, new Size(41), null, null, null, CancellationToken.None));
    }

    [PostgreSqlFact]
    public async Task CatalogReturnsPhotoArraysAndReadsLegacyNullsAsEmptyCollections()
    {
        await using var database = await PostgreSqlDatabase.CreateAsync();
        var product = DomainSamples.CreateProduct();
        const string photo = "https://example.com/side.jpg";
        var photographed = product.AddVariant(new Size(42.5f), new Color("Black"), new Sku("PHOTO"), new StockQuantity(1), [photo]);
        var legacy = product.AddVariant(new Size(43), new Color("Black"), new Sku("LEGACY"), new StockQuantity(1));
        await using (var setup = database.OpenContext())
        {
            setup.Products.Add(product);
            await setup.SaveChangesAsync();
            await setup.Database.ExecuteSqlInterpolatedAsync(
                $"""UPDATE "Variants" SET "AdditionalImages" = NULL WHERE "Id" = {legacy.Id}""");
        }

        await using var provider = BuildRepositoryServices(database);
        await using var scope = provider.CreateAsyncScope();
        var catalog = scope.ServiceProvider.GetRequiredService<ICatalogRepository>();
        var loaded = Assert.IsType<Product>(await catalog.FindActiveProductAsync(product.Id, CancellationToken.None));
        var variants = loaded.Variants.ToDictionary(variant => variant.Id);

        Assert.Equal(photo, Assert.Single(variants[photographed.Id].AdditionalImages));
        Assert.Empty(variants[legacy.Id].AdditionalImages);
    }

    [PostgreSqlFact]
    public async Task ShoppingRepositoryRollsBackAnOperationThatFailsAfterWriting()
    {
        await using var database = await PostgreSqlDatabase.CreateAsync();
        var owner = new User(new Nickname("Runner"));
        await using (var setup = database.OpenContext())
        {
            setup.Users.Add(owner);
            await setup.SaveChangesAsync();
        }

        await using var provider = BuildRepositoryServices(database);
        await using var scope = provider.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IShoppingRepository>();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var expected = new InvalidOperationException("Simulated failure after a database write.");

        var actual = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            repository.ChangeAsync<Cart>(owner.Id, async (user, token) =>
            {
                context.Carts.Add(new Cart(user));
                await context.SaveChangesAsync(token);
                throw expected;
            }, CancellationToken.None));

        Assert.Same(expected, actual);
        await using var verification = database.OpenContext();
        Assert.False(await verification.Carts.AnyAsync());
        Assert.True(await verification.Users.AnyAsync(user => user.Id == owner.Id));
    }

    private static Product CreateProduct(Brand brand, Currency currency, bool isActive = true)
        => new(brand, new ProductName("Road Runner"), new Description("Running shoes"),
            new Price(69.95m), currency, new ImageUrl("https://example.com/main.jpg"), isActive);

    private static ServiceProvider BuildRepositoryServices(PostgreSqlDatabase database)
    {
        var services = new ServiceCollection();
        services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(database.ConnectionString));
        services.AddShoppingRepositories();
        return services.BuildServiceProvider(validateScopes: true);
    }
}
