using SneakerShop.ValueObjects;
using SneakerShop.ValueObjects.Exceptions;
using Xunit;

namespace SneakerShop.Core.Tests.Domain;

public sealed class ValueObjectTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(99)]
    public void QuantityAcceptsItsBoundaryValues(int quantity)
        => Assert.Equal(quantity, new Quantity(quantity).Value);

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void QuantityRejectsValuesOutsideItsRange(int quantity)
        => Assert.Throws<ArgumentException>(() => new Quantity(quantity));

    [Theory]
    [InlineData(0)]
    [InlineData(10000)]
    public void StockCanBeEmptyOrAtTheMaximum(int stock)
        => Assert.Equal(stock, new StockQuantity(stock).Value);

    [Theory]
    [InlineData(-1)]
    [InlineData(10001)]
    public void StockRejectsValuesOutsideItsRange(int stock)
        => Assert.Throws<ArgumentException>(() => new StockQuantity(stock));

    [Theory]
    [InlineData(1f)]
    [InlineData(42.5f)]
    [InlineData(55f)]
    public void SizeAcceptsBoundariesAndHalfSizes(float size)
        => Assert.Equal(size, new Size(size).Value);

    [Theory]
    [InlineData(0.5f)]
    [InlineData(55.5f)]
    public void SizeRejectsValuesOutsideItsRange(float size)
        => Assert.Throws<InvalidSizeException>(() => new Size(size));

    [Fact]
    public void PriceRejectsZeroAndUsesDecimalArithmetic()
    {
        Assert.Throws<InvalidBasePriceException>(() => new Price(0));
        Assert.Equal(209.85m, (new Price(69.95m) * new Quantity(3)).Value);
    }

    [Fact]
    public void NicknameRejectsWhitespaceAndNamesOutsideItsLengthRange()
    {
        Assert.Throws<ArgumentNullOrWhiteSpaceException>(() => new Nickname("   "));
        Assert.Throws<ArgumentShortValueException>(() => new Nickname("AB"));
        Assert.Throws<ArgumentLongValueException>(() => new Nickname(new string('A', 31)));
    }

    [Fact]
    public void ValueObjectEqualityUsesBothTheTypeAndTheValue()
    {
        Assert.Equal(new Color("Black"), new Color("Black"));
        Assert.NotEqual(new Color("Black"), new Color("Blue"));
        Assert.False(new Color("Black").Equals(new Sku("Black")));
    }
}
