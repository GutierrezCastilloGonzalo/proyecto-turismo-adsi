using Pricing.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Pricing.UnitTests.Domain;

public sealed class ExchangeRateDomainTests
{
    private readonly Guid _usdId = Guid.NewGuid();
    private readonly Guid _penId = Guid.NewGuid();

    [Fact]
    public void Constructor_WithValidData_CreatesExchangeRate()
    {
        // Arrange
        var date = new DateOnly(2026, 8, 22);
        var buyRate = 3.750000m;
        var sellRate = 3.780000m;

        // Act
        var rate = new ExchangeRate(date, _usdId, _penId, buyRate, sellRate);

        // Assert
        Assert.NotEqual(Guid.Empty, rate.Id);
        Assert.Equal(date, rate.RateDate);
        Assert.Equal(_usdId, rate.BaseCurrencyId);
        Assert.Equal(_penId, rate.TargetCurrencyId);
        Assert.Equal(buyRate, rate.BuyRate);
        Assert.Equal(sellRate, rate.SellRate);
        Assert.True(rate.IsActive);
        Assert.Null(rate.DeletedAt);
    }

    [Fact]
    public void Constructor_WithIdenticalCurrencies_ThrowsDomainException()
    {
        // Arrange
        var date = new DateOnly(2026, 8, 22);

        // Act & Assert
        var ex = Assert.Throws<DomainException>(() =>
            new ExchangeRate(date, _usdId, _usdId, 1m, 1m)
        );
        Assert.Contains("no pueden ser iguales", ex.Message);
    }

    [Fact]
    public void Constructor_WithEmptyCurrencyId_ThrowsDomainException()
    {
        // Arrange
        var date = new DateOnly(2026, 8, 22);

        // Act & Assert
        Assert.Throws<DomainException>(() =>
            new ExchangeRate(date, Guid.Empty, _penId, 3.7m, 3.8m)
        );
        Assert.Throws<DomainException>(() =>
            new ExchangeRate(date, _usdId, Guid.Empty, 3.7m, 3.8m)
        );
    }

    [Theory]
    [InlineData(0, 3.75)]
    [InlineData(-1, 3.75)]
    [InlineData(3.75, 0)]
    [InlineData(3.75, -0.5)]
    public void Constructor_WithInvalidRates_ThrowsDomainException(
        decimal buyRate,
        decimal sellRate
    )
    {
        // Arrange
        var date = new DateOnly(2026, 8, 22);

        // Act & Assert
        Assert.Throws<DomainException>(() =>
            new ExchangeRate(date, _usdId, _penId, buyRate, sellRate)
        );
    }

    [Fact]
    public void Update_WithValidRates_UpdatesEntity()
    {
        // Arrange
        var rate = new ExchangeRate(new DateOnly(2026, 8, 22), _usdId, _penId, 3.7m, 3.8m);

        // Act
        rate.Update(3.72m, 3.82m);

        // Assert
        Assert.Equal(3.72m, rate.BuyRate);
        Assert.Equal(3.82m, rate.SellRate);
        Assert.NotNull(rate.UpdatedAt);
    }

    [Fact]
    public void ActivateAndDeactivate_TogglesStateCorrectly()
    {
        // Arrange
        var rate = new ExchangeRate(new DateOnly(2026, 8, 22), _usdId, _penId, 3.7m, 3.8m);

        // Act - Deactivate
        rate.Deactivate();

        // Assert
        Assert.False(rate.IsActive);
        Assert.NotNull(rate.DeletedAt);

        // Act - Activate
        rate.Activate();

        // Assert
        Assert.True(rate.IsActive);
        Assert.Null(rate.DeletedAt);
    }
}
