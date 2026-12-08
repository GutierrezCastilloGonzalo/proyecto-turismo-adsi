using Setup.Domain.Exceptions;

namespace Sales.Domain.Entities;

/// <summary>
/// Lo que costó una línea en el momento de cotizar: el precio tal como vino del tarifario
/// (<paramref name="OriginalAmount"/> en <paramref name="OriginalCurrency"/>), ya convertido a
/// la moneda del paquete (<paramref name="UnitAmount"/>), y con qué tasa y de qué fecha. Todo se
/// congela en la línea: la cotización histórica no se mueve si el tarifario o el TC cambian.
/// </summary>
/// <param name="ExchangeRateUsed">Null cuando la moneda del tarifario es la del paquete.</param>
/// <param name="RateDate">Fecha de la tasa aplicada; null si no hubo conversión.</param>
public sealed record LinePrice(
    decimal OriginalAmount,
    string OriginalCurrency,
    decimal UnitAmount,
    decimal? ExchangeRateUsed = null,
    DateOnly? RateDate = null
)
{
    /// <summary>Misma moneda: sin conversión ni tasa.</summary>
    public static LinePrice Same(decimal amount, string currency) => new(amount, currency, amount);

    internal void Validate()
    {
        DomainException.ThrowIf(OriginalAmount < 0, "El monto original no puede ser negativo.");
        DomainException.ThrowIf(UnitAmount < 0, "El monto unitario no puede ser negativo.");
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(OriginalCurrency) || OriginalCurrency.Trim().Length != 3,
            "La moneda debe ser un código ISO de 3 letras."
        );
        DomainException.ThrowIf(
            ExchangeRateUsed is <= 0,
            "El tipo de cambio debe ser mayor a cero."
        );
        DomainException.ThrowIf(
            ExchangeRateUsed is null != RateDate is null,
            "El tipo de cambio y su fecha van juntos."
        );
    }
}
