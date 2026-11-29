using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SneakerShop.Application.Models;
using SneakerShop.Application.Services;
using SneakerShop.Application.Services.Abstractions;
using SneakerShop.Domain.Enums;
using SneakerShop.Domain.Exceptions;
using SneakerShop.Infrastructure.EntityFramework;
using SneakerShop.Infrastructure.EntityFramework.RepositoriesEF;

Console.OutputEncoding = Encoding.UTF8;

const string connectionVariable = "ConnectionStrings__ApplicationDbContext";
var serverConnection = Environment.GetEnvironmentVariable(connectionVariable);
if (string.IsNullOrWhiteSpace(serverConnection))
{
    Console.Error.WriteLine($"Задай {connectionVariable} в этом терминале, как при запуске WebHost.");
    return 1;
}

var testDatabaseName = $"sneakershop_demo_{Guid.NewGuid():N}";
var exitCode = 0;

try
{
    var connection = new NpgsqlConnectionStringBuilder(serverConnection)
    {
        Database = testDatabaseName,
        Pooling = false
    };

    var services = new ServiceCollection();
    services.AddLogging();
    services.AddDbContext<ApplicationDbContext>(options => options.UseNpgsql(connection.ConnectionString));
    services.AddShoppingRepositories();
    services.AddSneakerShopApplication();

    await using var provider = services.BuildServiceProvider();
    await using var scope = provider.CreateAsyncScope();
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var databaseCreator = context.GetService<IRelationalDatabaseCreator>();

    await databaseCreator.CreateAsync();
    try
    {
        Console.WriteLine($"Временная база PostgreSQL: {testDatabaseName}");
        await context.Database.MigrateAsync();
        await RunScenarioAsync(scope.ServiceProvider);
    }
    finally
    {
        try
        {
            await databaseCreator.DeleteAsync();
            Console.WriteLine("Временная база удалена.");
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"Не удалось удалить временную базу {testDatabaseName}. {exception.Message}");
            exitCode = 1;
        }
    }
}
catch (Exception exception)
{
    Console.Error.WriteLine($"Проверка не прошла. {exception.Message}");
    return 1;
}

if (exitCode == 0)
    Console.WriteLine("Все проверки Application Layer прошли.");

return exitCode;

static async Task RunScenarioAsync(IServiceProvider services)
{
    var users = services.GetRequiredService<IUserApplicationService>();
    var catalog = services.GetRequiredService<ICatalogApplicationService>();
    var cart = services.GetRequiredService<ICartApplicationService>();
    var wishlist = services.GetRequiredService<IWishlistApplicationService>();

    var user = await users.CreateAsync(new("DemoRunner"));
    Check((await users.GetAsync(user.Id))?.Nickname == "DemoRunner", "Пользователь сохраняется и читается из базы.");

    const string sidePhoto = "https://example.com/shoe-side.jpg";
    var brand = await catalog.CreateBrandAsync(new("Demo Shoes", "https://example.com/logo.jpg", "Беговая обувь"));
    var product = await catalog.CreateProductAsync(new(brand.Id, "Road Runner", "Кроссовки для бега", 6990m, Currency.RUB,
        "https://example.com/shoe.jpg"));
    var variant = await catalog.CreateVariantAsync(new(product.Id, 42, "Чёрный", "DEMO-42", 3, [sidePhoto]));

    var found = await catalog.ListAsync(new(BrandId: brand.Id, Size: 42, MinPrice: 6000m, MaxPrice: 7000m));
    var wrongSize = await catalog.ListAsync(new(BrandId: brand.Id, Size: 43));
    var card = await catalog.GetAsync(product.Id);
    Check(found.Count == 1 && found[0].Id == product.Id && wrongSize.Count == 0 &&
        card is { Variants.Count: 1 } && card.Variants[0].QuantityInStock == 3 &&
        card.Variants[0].AdditionalImages.SequenceEqual([sidePhoto]),
        "Каталог фильтрует товары и возвращает наличие и фото в карточке.");

    var cartItem = await cart.AddAsync(user.Id, new(variant.Id, 2));
    await cart.AddAsync(user.Id, new(variant.Id));
    try
    {
        await cart.AddAsync(user.Id, new(variant.Id));
        throw new InvalidOperationException("Корзина приняла четвёртую пару при остатке в три пары.");
    }
    catch (InsufficientStockException exception) when (exception.RequestedQuantity == 4)
    {
        Console.WriteLine("[OK] Корзина отклоняет добавление сверх остатка.");
    }

    var savedCart = await cart.GetAsync(user.Id);
    Check(savedCart is { Items.Count: 1, Totals.Count: 1 } &&
        savedCart.Items[0].Id == cartItem.Id && savedCart.Items[0].Quantity == 3 &&
        savedCart.Totals[0] == new CartTotalModel(Currency.RUB, 20970m),
        "В корзине одна позиция, три пары и верная итоговая сумма.");
    await cart.RemoveAsync(user.Id, cartItem.Id);
    Check((await cart.GetAsync(user.Id)) is { Items.Count: 0 }, "Позиция удаляется из корзины.");

    await wishlist.AddAsync(user.Id, new(variant.Id));
    await wishlist.AddAsync(user.Id, new(variant.Id));
    var savedWishlist = await wishlist.GetAsync(user.Id);
    Check(savedWishlist is { Items.Count: 1 } && savedWishlist.Items[0].Variant.Id == variant.Id,
        "Повторное добавление в вишлист не создаёт дубликат.");
    await wishlist.ClearAsync(user.Id);
    Check((await wishlist.GetAsync(user.Id)) is { Items.Count: 0 }, "Вишлист очищается.");
}

static void Check(bool condition, string description)
{
    if (!condition)
        throw new InvalidOperationException(description);

    Console.WriteLine($"[OK] {description}");
}
