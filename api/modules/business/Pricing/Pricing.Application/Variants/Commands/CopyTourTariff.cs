using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Pricing.Application.Variants.Dtos;
using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Pricing.Application.Variants.Commands;

/// <summary>
/// Copia el tarifario completo de otro tour, con un ajuste porcentual opcional sobre todos los
/// importes. Reemplaza la "clonación masiva" del modelo viejo: allá se duplicaban filas de una
/// matriz; acá lo que se copia es la configuración (precio base, ejes, valores con su extra) más
/// las variantes ya materializadas con sus tramos.
///
/// <para>
/// Se copian también variantes y tramos a propósito: un tarifario a medias sería una trampa — el
/// tour destino parecería configurado pero cobraría distinto justo en los casos donde el tramo
/// manda sobre base + extras.
/// </para>
/// </summary>
public sealed record CopyTourTariffCommand(
    Guid TargetTourId,
    Guid SourceTourId,
    decimal PercentageAdjustment
) : IRequest<TourTariffResponse>;

public sealed class CopyTourTariffCommandValidator : AbstractValidator<CopyTourTariffCommand>
{
    public CopyTourTariffCommandValidator()
    {
        RuleFor(x => x.TargetTourId).NotEmpty();
        RuleFor(x => x.SourceTourId).NotEmpty();
        RuleFor(x => x)
            .Must(x => x.TargetTourId != x.SourceTourId)
            .WithMessage("El tour de origen y el de destino no pueden ser el mismo.");
        RuleFor(x => x.PercentageAdjustment)
            .GreaterThan(-100)
            .WithMessage(
                "Un ajuste de -100% o menos dejaría todo el tarifario en cero o negativo."
            );
    }
}

public sealed class CopyTourTariffCommandHandler(
    IUnitOfWork uow,
    IValidator<CopyTourTariffCommand> validator,
    ITourRepository tours,
    ICurrencyRepository currencies,
    ITourTariffRepository tariffs,
    ITourAttributeLineRepository lines,
    ITourAttributeValueRepository values,
    ITourVariantRepository variants,
    ITourVariantValueRepository variantValues,
    IVariantPriceTierRepository tiers
) : CommandHandler<CopyTourTariffCommand, TourTariffResponse>(uow, validator)
{
    protected override async Task<TourTariffResponse> Execute(
        CopyTourTariffCommand request,
        CancellationToken ct
    )
    {
        var target = await tours.FindByIdAsync(request.TargetTourId, ct);
        if (target is null)
            throw new NotFoundException($"Tour con Id '{request.TargetTourId}' no encontrado.");

        var sourceTariff =
            await tariffs.GetByTourIdAsync(request.SourceTourId, ct)
            ?? throw new NotFoundException(
                $"El tour de origen '{request.SourceTourId}' no tiene tarifario para copiar."
            );

        // No se pisa un tarifario existente: copiar encima dejaría ejes y variantes mezclados de
        // dos configuraciones distintas, que es peor que fallar.
        if (await tariffs.GetByTourIdAsync(request.TargetTourId, ct) is not null)
            throw new ConflictException(
                "El tour de destino ya tiene un tarifario. Archívalo antes de copiar otro."
            );

        var currency = await currencies.FindByIdAsync(sourceTariff.CurrencyId, ct);
        if (currency is null)
            throw new NotFoundException(
                $"Moneda con Id '{sourceTariff.CurrencyId}' no encontrada en el catálogo."
            );

        var multiplier = 1 + (request.PercentageAdjustment / 100m);

        var tariff = new TourTariff(
            request.TargetTourId,
            Adjust(sourceTariff.BasePrice, multiplier),
            sourceTariff.CurrencyId,
            TourTariff.BasePriceSources.Manual
        );
        tariffs.Add(tariff);

        // Mapa id-origen → id-destino, para poder recrear las variantes apuntando a los valores
        // nuevos y no a los del tour de origen.
        var valueMap = new Dictionary<Guid, TourAttributeValue>();

        var sourceLines = (await lines.ListByTourAsync(request.SourceTourId, ct))
            .Where(x => x.IsActive)
            .ToList();
        var sourceValues = await values.ListByTourAsync(request.SourceTourId, ct);
        var valuesByLine = sourceValues
            .Where(x => x.IsActive)
            .GroupBy(x => x.TourAttributeLineId)
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var sourceLine in sourceLines)
        {
            var line = new TourAttributeLine(
                request.TargetTourId,
                sourceLine.VariantAttributeId,
                sourceLine.CreationMode,
                sourceLine.SortOrder
            );
            lines.Add(line);

            if (!valuesByLine.TryGetValue(sourceLine.Id, out var lineValues))
                continue;

            foreach (var sourceValue in lineValues)
            {
                var value = new TourAttributeValue(
                    line.Id,
                    sourceValue.VariantAttributeValueId,
                    Adjust(sourceValue.PriceExtra, multiplier)
                );
                values.Add(value);
                valueMap[sourceValue.Id] = value;
            }
        }

        await CopyVariantsAsync(request, multiplier, valueMap, ct);

        return tariff.ToResponse(currency.Code);
    }

    private async Task CopyVariantsAsync(
        CopyTourTariffCommand request,
        decimal multiplier,
        IReadOnlyDictionary<Guid, TourAttributeValue> valueMap,
        CancellationToken ct
    )
    {
        var sourceVariants = (await variants.ListByTourAsync(request.SourceTourId, ct))
            .Where(x => x.IsActive)
            .ToList();
        if (sourceVariants.Count == 0)
            return;

        var sourceVariantValues = await variantValues.ListByVariantsAsync(
            [.. sourceVariants.Select(x => x.Id)],
            ct
        );
        var valuesByVariant = sourceVariantValues
            .GroupBy(x => x.TourVariantId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var sourceTiers = await tiers.ListByVariantsAsync(
            [.. sourceVariants.Select(x => x.Id)],
            ct
        );
        var tiersByVariant = sourceTiers
            .GroupBy(x => x.TourVariantId)
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var sourceVariant in sourceVariants)
        {
            if (!valuesByVariant.TryGetValue(sourceVariant.Id, out var combination))
                continue;

            // Si algún valor de la combinación estaba archivado no se copió, y la variante
            // quedaría incompleta: se omite entera en vez de crear algo a medias.
            var mapped = combination
                .Select(x => valueMap.TryGetValue(x.TourAttributeValueId, out var v) ? v : null)
                .ToList();
            if (mapped.Any(x => x is null))
                continue;

            var variant = new TourVariant(request.TargetTourId, [.. mapped.Select(x => x!.Id)]);
            variants.Add(variant);

            foreach (var value in mapped)
                variantValues.Add(
                    new TourVariantValue(
                        variant.Id,
                        value!.Id,
                        combination
                            .First(x => valueMap[x.TourAttributeValueId].Id == value.Id)
                            .VariantAttributeId
                    )
                );

            if (!tiersByVariant.TryGetValue(sourceVariant.Id, out var variantTiers))
                continue;

            foreach (var tier in variantTiers)
                tiers.Add(
                    new VariantPriceTier(
                        variant.Id,
                        tier.MinPax,
                        tier.MaxPax,
                        Adjust(tier.PricePerPax, multiplier)
                    )
                );
        }
    }

    /// <summary>Los extras pueden ser negativos, así que el piso en cero solo aplica al alza.</summary>
    private static decimal Adjust(decimal amount, decimal multiplier) =>
        decimal.Round(amount * multiplier, 2);
}
