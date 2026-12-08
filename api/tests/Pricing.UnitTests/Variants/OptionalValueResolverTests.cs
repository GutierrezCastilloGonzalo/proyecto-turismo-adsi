using Pricing.Application.Variants.Services;
using Pricing.Domain.Entities;
using Pricing.Domain.Enums;
using Setup.Domain.Exceptions;

namespace Pricing.UnitTests.Variants;

/// <summary>
/// Ejes <c>Never</c>: se eligen al reservar, no generan variante y no cambian el precio.
/// </summary>
public sealed class OptionalValueResolverTests
{
    private static readonly Guid TourId = Guid.NewGuid();

    private readonly FakeTourAttributeLineRepository _lines = new();
    private readonly FakeTourAttributeValueRepository _values = new();

    private readonly TourAttributeValue _vegan;
    private readonly TourAttributeValue _celiac;
    private readonly TourAttributeValue _hotelPickup;
    private readonly TourAttributeValue _adult;

    public OptionalValueResolverTests()
    {
        var dietLine = new TourAttributeLine(TourId, Guid.NewGuid(), VariantCreationMode.Never);
        var pickupLine = new TourAttributeLine(TourId, Guid.NewGuid(), VariantCreationMode.Never);
        var passengerLine = new TourAttributeLine(
            TourId,
            Guid.NewGuid(),
            VariantCreationMode.Dynamic
        );
        _lines.Items.AddRange([dietLine, pickupLine, passengerLine]);

        _vegan = new TourAttributeValue(dietLine.Id, Guid.NewGuid());
        _celiac = new TourAttributeValue(dietLine.Id, Guid.NewGuid());
        _hotelPickup = new TourAttributeValue(pickupLine.Id, Guid.NewGuid());
        _adult = new TourAttributeValue(passengerLine.Id, Guid.NewGuid());
        _values.Items.AddRange([_vegan, _celiac, _hotelPickup, _adult]);
    }

    private TourVariantCombinationResolver BuildResolver() => new(_lines, _values);

    [Fact]
    public async Task ResolveOptional_ReturnsEmpty_WhenNothingWasChosen()
    {
        var result = await BuildResolver().ResolveOptionalAsync(TourId, []);

        Assert.Empty(result);
    }

    [Fact]
    public async Task ResolveOptional_AcceptsOneValuePerNeverAxis()
    {
        var result = await BuildResolver()
            .ResolveOptionalAsync(TourId, [_vegan.Id, _hotelPickup.Id]);

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task ResolveOptional_Throws_WhenTwoValuesShareTheSameAxis()
    {
        var resolver = BuildResolver();

        await Assert.ThrowsAsync<DomainException>(() =>
            resolver.ResolveOptionalAsync(TourId, [_vegan.Id, _celiac.Id])
        );
    }

    [Fact]
    public async Task ResolveOptional_Throws_WhenTheAxisGeneratesVariants()
    {
        var resolver = BuildResolver();

        // 'adulto' es parte de la combinación, no una opción suelta de la línea.
        await Assert.ThrowsAsync<DomainException>(() =>
            resolver.ResolveOptionalAsync(TourId, [_adult.Id])
        );
    }

    [Fact]
    public async Task ResolveOptional_Throws_WhenValueBelongsToAnotherTour()
    {
        var otherLine = new TourAttributeLine(
            Guid.NewGuid(),
            Guid.NewGuid(),
            VariantCreationMode.Never
        );
        var otherValue = new TourAttributeValue(otherLine.Id, Guid.NewGuid());
        _lines.Items.Add(otherLine);
        _values.Items.Add(otherValue);

        var resolver = BuildResolver();

        await Assert.ThrowsAsync<DomainException>(() =>
            resolver.ResolveOptionalAsync(TourId, [otherValue.Id])
        );
    }

    [Fact]
    public async Task ResolveOptional_Throws_WhenValueDoesNotExist()
    {
        var resolver = BuildResolver();

        await Assert.ThrowsAsync<DomainException>(() =>
            resolver.ResolveOptionalAsync(TourId, [Guid.NewGuid()])
        );
    }

    [Fact]
    public async Task ResolveOptional_Throws_WhenTheAxisIsArchived()
    {
        var archivedLine = new TourAttributeLine(TourId, Guid.NewGuid(), VariantCreationMode.Never);
        archivedLine.Deactivate();
        var value = new TourAttributeValue(archivedLine.Id, Guid.NewGuid());
        _lines.Items.Add(archivedLine);
        _values.Items.Add(value);

        var resolver = BuildResolver();

        await Assert.ThrowsAsync<DomainException>(() =>
            resolver.ResolveOptionalAsync(TourId, [value.Id])
        );
    }
}
