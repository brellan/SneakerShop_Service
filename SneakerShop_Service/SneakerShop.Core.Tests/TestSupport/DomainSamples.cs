using SneakerShop.Domain.Entities;
using SneakerShop.Domain.Enums;
using SneakerShop.ValueObjects;

namespace SneakerShop.Core.Tests.TestSupport;

internal static class DomainSamples
{
    internal static Brand CreateBrand(string name = "Running")
        => new(new BrandName(name), new LogoUrl("https://example.com/logo.jpg"), new Description("Running shoes"));

    internal static Product CreateProduct(bool isActive = true)
        => new(CreateBrand(), new ProductName("Road Runner"), new Description("Running shoes"),
            new Price(69.95m), Currency.USD, new ImageUrl("https://example.com/main.jpg"), isActive);

    internal static ProductVariant CreateVariant(int stock = 3)
        => CreateProduct().AddVariant(new Size(42.5f), new Color("Black"), new Sku("RUN-425"), new StockQuantity(stock));
}
