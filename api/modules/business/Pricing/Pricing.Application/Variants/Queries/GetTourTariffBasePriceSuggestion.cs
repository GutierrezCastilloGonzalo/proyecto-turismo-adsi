using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using FluentValidation;
using I18n.Application.EntityTranslations;
using I18n.Domain.Translatable;
using MediatR;
using Pricing.Application.Shared.Services;
using Pricing.Application.Variants.Dtos;
using Setup.Domain.Exceptions;
using Suppliers.Domain.Entities;
using Suppliers.Domain.Repositories;

namespace Pricing.Application.Variants.Queries;

/// <summary>
/// Sólo lectura: arma la sugerencia de precio base sumando los costos de itinerario
/// convertidos a <see cref="TargetCurrencyId"/>, para que el admin la revise antes de guardarla
/// (con <c>UpsertTourTariffCommand</c>). PER_PERSON aporta su precio unitario; el resto aporta
/// su total de línea (Quantity × UnitPrice) con divisor 1 y <c>IsProratedAtSale = true</c>
/// ("se divide entre pasajeros al vender"). FREE no tiene monto: va a <c>ExcludedLines</c>.
/// </summary>
public sealed record GetTourTariffBasePriceSuggestionQuery(
    Guid TourId,
    Guid TargetCurrencyId,
    DateOnly AsOfDate
) : IRequest<TourTariffBasePriceSuggestionResponse>;

public sealed class GetTourTariffBasePriceSuggestionQueryValidator
    : AbstractValidator<GetTourTariffBasePriceSuggestionQuery>
{
    public GetTourTariffBasePriceSuggestionQueryValidator()
    {
        RuleFor(x => x.TourId).NotEmpty();
        RuleFor(x => x.TargetCurrencyId).NotEmpty();
    }
}

public sealed class GetTourTariffBasePriceSuggestionQueryHandler(
    ICurrencyRepository currencies,
    IItineraryRepository itineraries,
    IItineraryCostRepository itineraryCosts,
    ICurrencyConversionService currencyConversion,
    ISender sender,
    IValidator<GetTourTariffBasePriceSuggestionQuery> validator
) : IRequestHandler<GetTourTariffBasePriceSuggestionQuery, TourTariffBasePriceSuggestionResponse>
{
    private readonly record struct Conversion(
        decimal? Amount,
        decimal? ExchangeRateUsed,
        DateOnly? RateDate,
        decimal? QuotedRate = null,
        string? QuotedBase = null,
        string? QuotedTarget = null
    );

    public async Task<TourTariffBasePriceSuggestionResponse> Handle(
        GetTourTariffBasePriceSuggestionQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var targetCurrency =
            await currencies.FindByIdAsync(request.TargetCurrencyId, ct)
            ?? throw new NotFoundException(
                $"Moneda con Id '{request.TargetCurrencyId}' no encontrada."
            );

        var tourItineraries = await itineraries.FindByTourAsync(request.TourId, ct);
        if (tourItineraries.Count == 0)
            return Empty(targetCurrency.Id, targetCurrency.Code, request.AsOfDate, []);

        var itineraryDayById = tourItineraries.ToDictionary(i => i.Id, i => i.DayNumber);
        var allCosts = (
            await itineraryCosts.ListByItineraryIdsAsync([.. itineraryDayById.Keys], ct)
        )
            .OrderBy(x => itineraryDayById[x.ItineraryId])
            .ToList();

        var missing = new Dictionary<Guid, TourTariffMissingConversionResponse>();

        // FREE no tiene monto que sumar: va a ExcludedLines (informativo). Todo lo demás
        // entra a la suma: PER_PERSON aporta su precio unitario; el resto aporta su total de
        // línea con divisor 1 (se prorratea al vender).
        var excludedLines = new List<TourTariffExcludedLineResponse>();
        foreach (var cost in allCosts.Where(x => x.BillingUnit == ItineraryCost.BillingUnits.Free))
        {
            excludedLines.Add(
                new TourTariffExcludedLineResponse(
                    cost.Id,
                    cost.ItineraryId,
                    itineraryDayById[cost.ItineraryId],
                    cost.BillingUnit,
                    null,
                    null,
                    null,
                    null,
                    null
                )
            );
        }

        var costs = allCosts.Where(x => x.BillingUnit != ItineraryCost.BillingUnits.Free).ToList();
        if (costs.Count == 0)
            return Empty(targetCurrency.Id, targetCurrency.Code, request.AsOfDate, excludedLines);

        var serviceNames = await LoadServiceNamesAsync(costs.Select(c => c.ServiceId), ct);
        var lines = new List<TourTariffBasePriceLineResponse>();
        decimal perPaxTotal = 0;
        decimal groupTotal = 0;
        var canCalculate = true;

        foreach (var cost in costs)
        {
            // UnitPrice/CurrencyId son NOT NULL salvo FREE (regla de dominio) — el ! es seguro.
            var unitPrice = cost.UnitPrice!.Value;
            var sourceCurrencyId = cost.CurrencyId!.Value;
            var sourceCurrencyCode = cost.Currency?.Code ?? string.Empty;
            var isPerson = cost.BillingUnit == ItineraryCost.BillingUnits.PerPerson;

            // Persona: el aporte es el precio unitario. Resto: el total de línea (divisor 1,
            // se divide entre pasajeros al vender).
            var sourceAmount = isPerson ? unitPrice : cost.LineTotal;

            var conversion = await ConvertAsync(
                sourceAmount,
                sourceCurrencyId,
                sourceCurrencyCode,
                targetCurrency,
                request.AsOfDate,
                missing,
                ct
            );

            lines.Add(
                new TourTariffBasePriceLineResponse(
                    cost.Id,
                    cost.ItineraryId,
                    itineraryDayById[cost.ItineraryId],
                    cost.BillingUnit,
                    cost.Quantity,
                    unitPrice,
                    cost.LineTotal,
                    sourceCurrencyCode,
                    conversion.Amount,
                    conversion.ExchangeRateUsed,
                    conversion.RateDate,
                    !isPerson,
                    serviceNames.GetValueOrDefault(cost.ServiceId),
                    cost.Supplier?.Person?.DisplayName,
                    conversion.QuotedRate,
                    conversion.QuotedBase,
                    conversion.QuotedTarget
                )
            );
            if (conversion.Amount is { } converted)
            {
                if (isPerson)
                    perPaxTotal += converted;
                else
                    groupTotal += converted;
            }
            else
                canCalculate = false;
        }

        return new TourTariffBasePriceSuggestionResponse(
            targetCurrency.Id,
            targetCurrency.Code,
            request.AsOfDate,
            lines,
            excludedLines,
            [.. missing.Values],
            perPaxTotal,
            perPaxTotal,
            groupTotal,
            canCalculate
        );
    }

    /// <summary>
    /// Misma moneda → sin tasa, monto tal cual. Si no, delega en
    /// <see cref="ICurrencyConversionService"/> (directo o inverso); si no hay tasa, registra el
    /// par en <paramref name="missing"/> y devuelve sin monto en vez de tirar.
    /// </summary>
    /// <summary>Nombres de servicio en el idioma del admin (viven como traducción).</summary>
    private async Task<IReadOnlyDictionary<Guid, string>> LoadServiceNamesAsync(
        IEnumerable<Guid> serviceIds,
        CancellationToken ct
    )
    {
        var ids = serviceIds.Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<Guid, string>();
        var rows = await sender.Send(
            new GetEntityTranslationsByEntityIdsQuery
            {
                EntityTypes = [CatalogEntityTypes.Service],
                EntityIds = ids,
                Locales = [TranslatableRegistry.AdminLocale],
                Fields = ["name"],
            },
            ct
        );
        return rows.Where(r => string.Equals(r.Field, "name", StringComparison.OrdinalIgnoreCase))
            .GroupBy(r => r.EntityId)
            .ToDictionary(g => g.Key, g => g.First().Value);
    }

    private async Task<Conversion> ConvertAsync(
        decimal amount,
        Guid sourceCurrencyId,
        string sourceCurrencyCode,
        Catalog.Domain.Entities.Currency targetCurrency,
        DateOnly asOfDate,
        Dictionary<Guid, TourTariffMissingConversionResponse> missing,
        CancellationToken ct
    )
    {
        if (sourceCurrencyId == targetCurrency.Id)
            return new Conversion(amount, null, null);

        try
        {
            var result = await currencyConversion.ConvertAsync(
                amount,
                sourceCurrencyId,
                targetCurrency.Id,
                asOfDate,
                sourceCurrencyCode,
                targetCurrency.Code,
                ct
            );
            var (quotedBase, quotedTarget) = result.QuotedIsInverse
                ? (targetCurrency.Code, sourceCurrencyCode)
                : (sourceCurrencyCode, targetCurrency.Code);
            return new Conversion(
                result.ConvertedAmount,
                result.ExchangeRateUsed,
                result.RateDate,
                result.QuotedRate,
                result.QuotedRate is null ? null : quotedBase,
                result.QuotedRate is null ? null : quotedTarget
            );
        }
        catch (ConflictException)
        {
            missing.TryAdd(
                sourceCurrencyId,
                new TourTariffMissingConversionResponse(
                    sourceCurrencyId,
                    sourceCurrencyCode,
                    targetCurrency.Id,
                    targetCurrency.Code
                )
            );
            return default;
        }
    }

    private static TourTariffBasePriceSuggestionResponse Empty(
        Guid targetCurrencyId,
        string targetCurrencyCode,
        DateOnly asOfDate,
        IReadOnlyList<TourTariffExcludedLineResponse> excludedLines
    ) =>
        new(
            targetCurrencyId,
            targetCurrencyCode,
            asOfDate,
            [],
            excludedLines,
            [],
            0,
            0,
            0,
            CanCalculate: false
        );
}
