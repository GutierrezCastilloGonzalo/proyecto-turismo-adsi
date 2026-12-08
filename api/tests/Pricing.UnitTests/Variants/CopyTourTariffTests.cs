using Catalog.Domain.Entities;
using Pricing.Application.Variants.Commands;
using Pricing.Application.Variants.Dtos;
using Pricing.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Pricing.UnitTests.Variants;

/// <summary>
/// Copiar un tarifario tiene que recrear la configuración apuntando a los valores NUEVOS del tour
/// destino, no a los del origen. Eso es lo que más fácil se rompe, así que es lo que más se prueba.
/// </summary>
public sealed class CopyTourTariffTests
{
    private readonly FakeTourRepository _tours = new();
    private readonly FakeCurrencyRepository _currencies = new();
    private readonly FakeTourTariffRepository _tariffs = new();
    private readonly FakeTourAttributeLineRepository _lines = new();
    private readonly FakeTourAttributeValueRepository _values;
    private readonly FakeTourVariantRepository _variants = new();
    private readonly FakeTourVariantValueRepository _variantValues = new();
    private readonly FakeVariantPriceTierRepository _tiers = new();
    private readonly FakeVariantUnitOfWork _uow = new();

    private readonly Guid _sourceTourId;
    private readonly Guid _targetTourId;
    private readonly Currency _usd = new("USD", "US Dollar", "$");
    private readonly Guid _modalityAttributeId = Guid.NewGuid();
    private readonly Guid _passengerAttributeId = Guid.NewGuid();

    private readonly TourAttributeValue _sourcePrivate;
    private readonly TourAttributeValue _sourceAdult;
    private readonly TourAttributeValue _sourceStudent;

    public CopyTourTariffTests()
    {
        _values = new FakeTourAttributeValueRepository(_lines);

        var sourceTour = new Tour(days: 4, nights: 3);
        var targetTour = new Tour(days: 4, nights: 3);
        _tours.Items.AddRange([sourceTour, targetTour]);
        _sourceTourId = sourceTour.Id;
        _targetTourId = targetTour.Id;

        _currencies.Items.Add(_usd);
        _tariffs.Items.Add(new TourTariff(_sourceTourId, 1000m, _usd.Id));

        var modalityLine = new TourAttributeLine(_sourceTourId, _modalityAttributeId);
        var passengerLine = new TourAttributeLine(
            _sourceTourId,
            _passengerAttributeId,
            sortOrder: 1
        );
        _lines.Items.AddRange([modalityLine, passengerLine]);

        _sourcePrivate = new TourAttributeValue(modalityLine.Id, Guid.NewGuid(), 200m);
        _sourceAdult = new TourAttributeValue(passengerLine.Id, Guid.NewGuid(), 0m);
        _sourceStudent = new TourAttributeValue(passengerLine.Id, Guid.NewGuid(), -100m);
        _values.Items.AddRange([_sourcePrivate, _sourceAdult, _sourceStudent]);
    }

    private CopyTourTariffCommandHandler BuildHandler() =>
        new(
            _uow,
            new CopyTourTariffCommandValidator(),
            _tours,
            _currencies,
            _tariffs,
            _lines,
            _values,
            _variants,
            _variantValues,
            _tiers
        );

    private Task<TourTariffResponse> CopyAsync(decimal adjustment = 0) =>
        BuildHandler()
            .Handle(
                new CopyTourTariffCommand(_targetTourId, _sourceTourId, adjustment),
                CancellationToken.None
            );

    private TourVariant SeedSourceVariant(params TourAttributeValue[] values)
    {
        var variant = new TourVariant(_sourceTourId, [.. values.Select(x => x.Id)]);
        _variants.Items.Add(variant);
        foreach (var value in values)
        {
            var line = _lines.Items.First(l => l.Id == value.TourAttributeLineId);
            _variantValues.Items.Add(
                new TourVariantValue(variant.Id, value.Id, line.VariantAttributeId)
            );
        }
        return variant;
    }

    private List<Guid> TargetLineIds() =>
        [.. _lines.Items.Where(x => x.TourId == _targetTourId).Select(x => x.Id)];

    [Fact]
    public async Task Copy_RecreatesTheTariffAndItsAxes()
    {
        var response = await CopyAsync();

        var target = _tariffs.Items.Single(x => x.TourId == _targetTourId);
        Assert.Equal(1000m, target.BasePrice);
        Assert.Equal(_usd.Id, target.CurrencyId);
        Assert.Equal("USD", response.Currency);

        var targetLines = _lines.Items.Where(x => x.TourId == _targetTourId).ToList();
        Assert.Equal(2, targetLines.Count);
        Assert.Contains(targetLines, x => x.VariantAttributeId == _modalityAttributeId);
        Assert.Contains(targetLines, x => x.VariantAttributeId == _passengerAttributeId);
    }

    [Fact]
    public async Task Copy_PointsTheNewValuesAtTheNewLines_NotTheSourceOnes()
    {
        await CopyAsync();

        var sourceLineIds = _lines
            .Items.Where(x => x.TourId == _sourceTourId)
            .Select(x => x.Id)
            .ToList();
        var targetLineIds = TargetLineIds();

        var newValues = _values
            .Items.Where(x => !sourceLineIds.Contains(x.TourAttributeLineId))
            .ToList();
        Assert.Equal(3, newValues.Count);
        Assert.All(newValues, v => Assert.Contains(v.TourAttributeLineId, targetLineIds));
    }

    [Fact]
    public async Task Copy_AppliesThePercentageToBaseAndExtras_KeepingDiscountsNegative()
    {
        await CopyAsync(adjustment: 10);

        var target = _tariffs.Items.Single(x => x.TourId == _targetTourId);
        Assert.Equal(1100m, target.BasePrice);

        var targetLineIds = TargetLineIds();
        var extras = _values
            .Items.Where(x => targetLineIds.Contains(x.TourAttributeLineId))
            .Select(x => x.PriceExtra)
            .OrderBy(x => x)
            .ToList();

        // -100 → -110 (el descuento también escala), 0 → 0, 200 → 220.
        Assert.Equal([-110m, 0m, 220m], extras);
    }

    [Fact]
    public async Task Copy_RecreatesVariantsWithTheirTiers()
    {
        var sourceVariant = SeedSourceVariant(_sourcePrivate, _sourceAdult);
        _tiers.Items.Add(new VariantPriceTier(sourceVariant.Id, 2, 4, 900m));

        await CopyAsync(adjustment: 10);

        var targetVariant = _variants.Items.Single(x => x.TourId == _targetTourId);
        Assert.NotEqual(sourceVariant.Id, targetVariant.Id);

        var targetTier = _tiers.Items.Single(x => x.TourVariantId == targetVariant.Id);
        Assert.Equal(990m, targetTier.PricePerPax);
        Assert.Equal(2, targetTier.MinPax);
        Assert.Equal(4, targetTier.MaxPax);
    }

    [Fact]
    public async Task Copy_MakesTheNewVariantReferenceTheNewValues()
    {
        var sourceVariant = SeedSourceVariant(_sourcePrivate, _sourceAdult);

        await CopyAsync();

        var targetVariant = _variants.Items.Single(x => x.TourId == _targetTourId);
        var targetCombination = _variantValues
            .Items.Where(x => x.TourVariantId == targetVariant.Id)
            .ToList();

        Assert.Equal(2, targetCombination.Count);
        // Ninguno puede apuntar a un valor del tour de origen.
        var sourceValueIds = new[] { _sourcePrivate.Id, _sourceAdult.Id, _sourceStudent.Id };
        Assert.All(
            targetCombination,
            x => Assert.DoesNotContain(x.TourAttributeValueId, sourceValueIds)
        );
        Assert.Contains(targetCombination, x => x.VariantAttributeId == _modalityAttributeId);
        Assert.Contains(targetCombination, x => x.VariantAttributeId == _passengerAttributeId);
        Assert.NotEqual(sourceVariant.CombinationSignature, targetVariant.CombinationSignature);
    }

    [Fact]
    public async Task Copy_SkipsVariantsWhoseValuesWereArchived()
    {
        SeedSourceVariant(_sourcePrivate, _sourceStudent);
        _sourceStudent.Deactivate();

        await CopyAsync();

        // La combinación quedaría incompleta, así que no se copia a medias.
        Assert.DoesNotContain(_variants.Items, x => x.TourId == _targetTourId);
    }

    [Fact]
    public async Task Copy_Throws_WhenTargetAlreadyHasATariff()
    {
        _tariffs.Items.Add(new TourTariff(_targetTourId, 500m, _usd.Id));

        await Assert.ThrowsAsync<ConflictException>(() => CopyAsync());
    }

    [Fact]
    public async Task Copy_Throws_WhenSourceHasNoTariff()
    {
        _tariffs.Items.Clear();

        await Assert.ThrowsAsync<NotFoundException>(() => CopyAsync());
    }

    // Estas dos las corta el validador en el pipeline de MediatR, no el handler: `Handle` no valida.

    [Fact]
    public void Validator_Rejects_WhenSourceAndTargetAreTheSameTour()
    {
        var result = new CopyTourTariffCommandValidator().Validate(
            new CopyTourTariffCommand(_sourceTourId, _sourceTourId, 0)
        );

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(-100)]
    [InlineData(-150)]
    public void Validator_Rejects_AnAdjustmentThatWouldWipeThePricing(decimal adjustment)
    {
        var result = new CopyTourTariffCommandValidator().Validate(
            new CopyTourTariffCommand(_targetTourId, _sourceTourId, adjustment)
        );

        Assert.False(result.IsValid);
    }
}
