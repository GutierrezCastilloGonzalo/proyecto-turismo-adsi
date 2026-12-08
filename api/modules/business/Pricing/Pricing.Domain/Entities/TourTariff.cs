using Catalog.Domain.Entities;
using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Pricing.Domain.Entities;

/// <summary>
/// Cabecera del tarifario de un tour: precio base <b>por pasajero</b> y la moneda en la que se
/// expresa todo el tarifario. Los extras de cada valor (<see cref="TourAttributeValue.PriceExtra"/>)
/// y los tramos (<see cref="VariantPriceTier"/>) heredan esta moneda — no se suman importes de
/// monedas distintas; la conversión a la moneda de la reserva ocurre recién al vender.
/// </summary>
public sealed class TourTariff : AggregateRoot
{
    public Guid TourId { get; private set; }
    public Catalog.Domain.Entities.Tour Tour { get; private set; } = null!;

    /// <summary>Precio base por pasajero, antes de los extras de los valores elegidos.</summary>
    public decimal BasePrice { get; private set; }

    public Guid CurrencyId { get; private set; }
    public Currency Currency { get; private set; } = null!;

    /// <summary>
    /// De dónde salió <see cref="BasePrice"/>: cargado a mano, o sumado desde los costos de
    /// itinerario PER_PERSON convertidos a la moneda elegida (ver
    /// GetTourTariffBasePriceSuggestionQuery). Sólo informativo por ahora — no cambia la
    /// validación ni el cálculo de precios.
    /// </summary>
    public string BasePriceSource { get; private set; } = null!;

    /// <summary>
    /// Último precio que salió del cálculo por costos de itinerario, aunque después se haya
    /// editado a mano. Con <see cref="BasePriceSource"/> = Calculated coincide con
    /// <see cref="BasePrice"/>; con Manual, es la referencia contra la que se editó (null si el
    /// tarifario nunca se calculó).
    /// </summary>
    public decimal? CalculatedBasePrice { get; private set; }

    public static class BasePriceSources
    {
        public const string Manual = "Manual";
        public const string Calculated = "Calculated";
    }

    private static readonly string[] ValidBasePriceSources =
    [
        BasePriceSources.Manual,
        BasePriceSources.Calculated,
    ];

    private TourTariff() { }

    public TourTariff(
        Guid tourId,
        decimal basePrice,
        Guid currencyId,
        string basePriceSource = BasePriceSources.Manual,
        decimal? calculatedBasePrice = null
    )
    {
        DomainException.ThrowIf(tourId == Guid.Empty, "El tour es obligatorio.");
        Validate(basePrice, currencyId, basePriceSource, calculatedBasePrice);

        TourId = tourId;
        BasePrice = basePrice;
        CurrencyId = currencyId;
        BasePriceSource = basePriceSource;
        CalculatedBasePrice = ResolveCalculated(basePrice, basePriceSource, calculatedBasePrice);
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void Update(
        decimal basePrice,
        Guid currencyId,
        string basePriceSource = BasePriceSources.Manual,
        decimal? calculatedBasePrice = null
    )
    {
        Validate(basePrice, currencyId, basePriceSource, calculatedBasePrice);

        BasePrice = basePrice;
        CurrencyId = currencyId;
        BasePriceSource = basePriceSource;
        CalculatedBasePrice = ResolveCalculated(basePrice, basePriceSource, calculatedBasePrice);
        TouchUpdatedAt();
    }

    public void Deactivate() => SoftDelete();

    public void Activate() => Restore();

    /// <summary>Un precio Calculated es, por definición, su propio valor calculado.</summary>
    private static decimal? ResolveCalculated(
        decimal basePrice,
        string basePriceSource,
        decimal? calculatedBasePrice
    ) => basePriceSource == BasePriceSources.Calculated ? basePrice : calculatedBasePrice;

    private static void Validate(
        decimal basePrice,
        Guid currencyId,
        string basePriceSource,
        decimal? calculatedBasePrice
    )
    {
        DomainException.ThrowIf(basePrice < 0, "El precio base no puede ser negativo.");
        DomainException.ThrowIf(
            calculatedBasePrice < 0,
            "El precio calculado no puede ser negativo."
        );
        DomainException.ThrowIf(currencyId == Guid.Empty, "La moneda es obligatoria.");
        DomainException.ThrowIf(
            !ValidBasePriceSources.Contains(basePriceSource),
            "El origen del precio base debe ser Manual o Calculated."
        );
    }
}
