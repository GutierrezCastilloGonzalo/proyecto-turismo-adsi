using Pricing.Application.Variants.Commands;
using Setup.Domain.Exceptions;

namespace Pricing.UnitTests.Variants;

public sealed class TourTariffSyncPairTests
{
    private static readonly string[] CostCurrencies = ["PEN", "USD"];

    [Theory]
    [InlineData("PEN", "RSD")]
    [InlineData("usd", "rsd")]
    public void Accepts_A_Cost_Currency_Into_Another_Currency(string from, string to) =>
        TourTariffSyncPair.EnsureNeeded(CostCurrencies, from, to);

    [Fact]
    public void Rejects_A_Base_Currency_The_Tour_Does_Not_Cost_In()
    {
        var ex = Assert.Throws<ConflictException>(() =>
            TourTariffSyncPair.EnsureNeeded(CostCurrencies, "EUR", "RSD")
        );
        Assert.Contains("EUR", ex.Message);
    }

    [Fact]
    public void Rejects_The_Same_Currency_On_Both_Sides() =>
        Assert.Throws<ConflictException>(() =>
            TourTariffSyncPair.EnsureNeeded(CostCurrencies, "PEN", "pen")
        );
}
