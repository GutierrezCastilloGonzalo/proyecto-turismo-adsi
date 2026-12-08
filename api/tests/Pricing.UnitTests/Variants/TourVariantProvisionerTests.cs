using Pricing.Application.Variants.Services;
using Pricing.Domain.Entities;
using Pricing.Domain.Enums;

namespace Pricing.UnitTests.Variants;

public sealed class TourVariantProvisionerTests
{
    private static readonly Guid TourId = Guid.NewGuid();

    private readonly FakeTourAttributeLineRepository _lines = new();
    private readonly FakeTourAttributeValueRepository _values = new();
    private readonly FakeTourVariantRepository _variants = new();
    private readonly FakeTourVariantValueRepository _variantValues = new();

    private readonly Guid _modalityAttributeId = Guid.NewGuid();
    private readonly Guid _passengerAttributeId = Guid.NewGuid();
    private readonly TourAttributeValue _private;
    private readonly TourAttributeValue _adult;

    public TourVariantProvisionerTests()
    {
        var modalityLine = new TourAttributeLine(TourId, _modalityAttributeId);
        var passengerLine = new TourAttributeLine(TourId, _passengerAttributeId);
        _lines.Items.Add(modalityLine);
        _lines.Items.Add(passengerLine);

        _private = new TourAttributeValue(modalityLine.Id, Guid.NewGuid(), 80m);
        _adult = new TourAttributeValue(passengerLine.Id, Guid.NewGuid());
        _values.Items.AddRange([_private, _adult]);
    }

    private TourVariantProvisioner BuildProvisioner() =>
        new(new TourVariantCombinationResolver(_lines, _values), _variants, _variantValues);

    [Fact]
    public async Task GetOrCreate_CreatesVariantWithOneValuePerAxis_OnFirstSale()
    {
        var variant = (
            await BuildProvisioner().GetOrCreateAsync(TourId, [_private.Id, _adult.Id])
        ).Variant;

        Assert.Single(_variants.Items);
        Assert.Equal(TourId, variant.TourId);

        var values = _variantValues.Items;
        Assert.Equal(2, values.Count);
        Assert.All(values, v => Assert.Equal(variant.Id, v.TourVariantId));
        Assert.Contains(values, v => v.VariantAttributeId == _modalityAttributeId);
        Assert.Contains(values, v => v.VariantAttributeId == _passengerAttributeId);
    }

    [Fact]
    public async Task GetOrCreate_ReusesVariant_WhenCombinationWasAlreadySold()
    {
        var provisioner = BuildProvisioner();

        var first = await provisioner.GetOrCreateAsync(TourId, [_private.Id, _adult.Id]);
        var second = await provisioner.GetOrCreateAsync(TourId, [_adult.Id, _private.Id]);

        Assert.Equal(first.Variant.Id, second.Variant.Id);
        Assert.Single(_variants.Items);
        Assert.Equal(2, _variantValues.Items.Count);
    }

    [Fact]
    public async Task GetOrCreate_CreatesVariant_WhenCombinationIsPartial()
    {
        // Subconjuntos se materializan: la variante se identifica con lo elegido.
        var variant = (await BuildProvisioner().GetOrCreateAsync(TourId, [_private.Id])).Variant;

        Assert.Single(_variants.Items);
        Assert.Equal(1, _variantValues.Items.Count(x => x.TourVariantId == variant.Id));
    }

    [Fact]
    public async Task GetOrCreate_IgnoresNeverAxis()
    {
        _lines.Items.Add(new TourAttributeLine(TourId, Guid.NewGuid(), VariantCreationMode.Never));

        var variant = (
            await BuildProvisioner().GetOrCreateAsync(TourId, [_private.Id, _adult.Id])
        ).Variant;

        Assert.Equal(2, _variantValues.Items.Count(x => x.TourVariantId == variant.Id));
    }
}
