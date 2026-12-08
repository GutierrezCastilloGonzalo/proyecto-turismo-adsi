using Catalog.Domain.Entities;
using Pricing.Application.Variants.Services;
using Pricing.Domain.Entities;
using Pricing.Domain.Enums;
using Setup.Domain.Exceptions;

namespace Pricing.UnitTests.Variants;

public sealed class VariantPricingServiceTests
{
    private static readonly Guid TourId = Guid.NewGuid();

    private readonly FakeTourTariffRepository _tariffs = new();
    private readonly FakeCurrencyRepository _currencies = new();
    private readonly FakeTourAttributeLineRepository _lines = new();
    private readonly FakeTourAttributeValueRepository _values = new();
    private readonly FakeTourVariantRepository _variants = new();
    private readonly FakeVariantPriceTierRepository _tiers = new();

    private readonly Currency _usd = new("USD", "US Dollar", "$");

    private readonly TourAttributeLine _modalityLine;
    private readonly TourAttributeLine _passengerLine;
    private readonly TourAttributeValue _shared;
    private readonly TourAttributeValue _private;
    private readonly TourAttributeValue _adult;
    private readonly TourAttributeValue _student;

    public VariantPricingServiceTests()
    {
        _currencies.Items.Add(_usd);
        _tariffs.Items.Add(new TourTariff(TourId, 100m, _usd.Id));

        _modalityLine = new TourAttributeLine(TourId, Guid.NewGuid(), VariantCreationMode.Dynamic);
        _passengerLine = new TourAttributeLine(TourId, Guid.NewGuid(), VariantCreationMode.Dynamic);
        _lines.Items.Add(_modalityLine);
        _lines.Items.Add(_passengerLine);

        _shared = new TourAttributeValue(_modalityLine.Id, Guid.NewGuid(), 0m);
        _private = new TourAttributeValue(_modalityLine.Id, Guid.NewGuid(), 80m);
        _adult = new TourAttributeValue(_passengerLine.Id, Guid.NewGuid(), 0m);
        _student = new TourAttributeValue(_passengerLine.Id, Guid.NewGuid(), -10m);
        _values.Items.AddRange([_shared, _private, _adult, _student]);
    }

    private VariantPricingService BuildService() =>
        new(
            _tariffs,
            _currencies,
            new TourVariantCombinationResolver(_lines, _values),
            _variants,
            _tiers
        );

    private TourVariant SeedVariant(params TourAttributeValue[] values)
    {
        var variant = new TourVariant(TourId, [.. values.Select(x => x.Id)]);
        _variants.Items.Add(variant);
        return variant;
    }

    [Fact]
    public async Task Calculate_SumsBasePlusExtras_WhenVariantDoesNotExistYet()
    {
        var result = await BuildService()
            .CalculateAsync(TourId, [_private.Id, _adult.Id], paxCount: 2);

        Assert.Equal(180m, result.PricePerPax);
        Assert.False(result.FromTier);
        Assert.Null(result.TourVariantId);
        Assert.Equal("USD", result.CurrencyCode);
    }

    [Fact]
    public async Task Calculate_AppliesNegativeExtra()
    {
        var result = await BuildService()
            .CalculateAsync(TourId, [_shared.Id, _student.Id], paxCount: 1);

        Assert.Equal(90m, result.PricePerPax);
    }

    [Fact]
    public async Task Calculate_PrefersTier_WhenVariantExistsAndTierCoversPax()
    {
        var variant = SeedVariant(_private, _adult);
        _tiers.Items.Add(new VariantPriceTier(variant.Id, 4, 8, 120m));

        var result = await BuildService()
            .CalculateAsync(TourId, [_private.Id, _adult.Id], paxCount: 6);

        Assert.Equal(120m, result.PricePerPax);
        Assert.True(result.FromTier);
        Assert.Equal(variant.Id, result.TourVariantId);
    }

    [Fact]
    public async Task Calculate_FallsBackToBasePlusExtras_WhenNoTierCoversPax()
    {
        var variant = SeedVariant(_private, _adult);
        _tiers.Items.Add(new VariantPriceTier(variant.Id, 4, 8, 120m));

        var result = await BuildService()
            .CalculateAsync(TourId, [_private.Id, _adult.Id], paxCount: 2);

        Assert.Equal(180m, result.PricePerPax);
        Assert.False(result.FromTier);
        Assert.Equal(variant.Id, result.TourVariantId);
    }

    [Fact]
    public async Task Calculate_PricesSubset_WhenCombinationIsIncomplete()
    {
        // Subconjuntos cotizan: lo no elegido va a base (100 + 80 privado).
        var result = await BuildService().CalculateAsync(TourId, [_private.Id], paxCount: 2);

        Assert.Equal(180m, result.PricePerPax);
        Assert.False(result.FromTier);
        Assert.Null(result.TourVariantId);
    }

    [Fact]
    public async Task Calculate_Throws_WhenTwoValuesShareTheSameAxis()
    {
        var service = BuildService();

        await Assert.ThrowsAsync<DomainException>(() =>
            service.CalculateAsync(TourId, [_shared.Id, _private.Id], paxCount: 2)
        );
    }

    [Fact]
    public async Task Calculate_Throws_WhenAxisIsNeverAndIsSentAsPartOfTheCombination()
    {
        var pickupLine = new TourAttributeLine(TourId, Guid.NewGuid(), VariantCreationMode.Never);
        _lines.Items.Add(pickupLine);
        var hotelPickup = new TourAttributeValue(pickupLine.Id, Guid.NewGuid());
        _values.Items.Add(hotelPickup);

        var service = BuildService();

        await Assert.ThrowsAsync<DomainException>(() =>
            service.CalculateAsync(TourId, [_private.Id, _adult.Id, hotelPickup.Id], paxCount: 2)
        );
    }

    [Fact]
    public async Task Calculate_IgnoresNeverAxis_WhenBuildingTheRequiredCombination()
    {
        _lines.Items.Add(new TourAttributeLine(TourId, Guid.NewGuid(), VariantCreationMode.Never));

        var result = await BuildService()
            .CalculateAsync(TourId, [_private.Id, _adult.Id], paxCount: 2);

        Assert.Equal(180m, result.PricePerPax);
    }

    [Fact]
    public async Task Calculate_Throws_WhenValueBelongsToAnotherTour()
    {
        var otherLine = new TourAttributeLine(Guid.NewGuid(), Guid.NewGuid());
        var otherValue = new TourAttributeValue(otherLine.Id, Guid.NewGuid());
        _lines.Items.Add(otherLine);
        _values.Items.Add(otherValue);

        var service = BuildService();

        await Assert.ThrowsAsync<DomainException>(() =>
            service.CalculateAsync(TourId, [_private.Id, _adult.Id, otherValue.Id], 2)
        );
    }

    [Fact]
    public async Task Calculate_Throws_WhenTourHasNoTariff()
    {
        var service = BuildService();

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.CalculateAsync(Guid.NewGuid(), [], paxCount: 2)
        );
    }

    [Fact]
    public async Task Calculate_Throws_WhenPaxCountIsNotPositive()
    {
        var service = BuildService();

        await Assert.ThrowsAsync<DomainException>(() =>
            service.CalculateAsync(TourId, [_private.Id, _adult.Id], paxCount: 0)
        );
    }

    [Fact]
    public async Task Calculate_Throws_WhenDiscountsDriveThePriceBelowZero()
    {
        _tariffs.Items.Clear();
        _tariffs.Items.Add(new TourTariff(TourId, 5m, _usd.Id));

        var service = BuildService();

        await Assert.ThrowsAsync<DomainException>(() =>
            service.CalculateAsync(TourId, [_shared.Id, _student.Id], paxCount: 1)
        );
    }
}
