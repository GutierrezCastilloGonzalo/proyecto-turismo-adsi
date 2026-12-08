namespace Pricing.Application.ExchangeRates.Sync;

public sealed record ExchangeRateSourceQuote(DateOnly RateDate, decimal BuyRate, decimal SellRate);

public sealed record ExchangeRateFetchResult(
    IReadOnlyList<ExchangeRateSourceQuote> Quotes,
    string SourceUrl
);

/// <summary>
/// Una fuente sabe qué pares cubre y no cubre — nadie más decide eso por ella. El handler de
/// sync recorre las fuentes registradas y usa la primera cuyo <see cref="Supports"/> de true.
/// </summary>
public interface IExchangeRateSource
{
    /// <summary>Nombre visible: queda grabado en <c>ExchangeRateSyncRun.SourceName</c>.</summary>
    string Name { get; }

    bool Supports(string baseCurrencyCode, string targetCurrencyCode);

    /// <summary>
    /// Sólo se llama cuando <see cref="Supports"/> ya dio true para el par. Puede tirar
    /// <see cref="ExchangeRateSourceRangeNotSupportedException"/> si cubre el par pero no ese
    /// rango de fechas puntual (ej. una fuente que sólo da "hoy").
    /// </summary>
    Task<ExchangeRateFetchResult> FetchAsync(
        string baseCurrencyCode,
        string targetCurrencyCode,
        DateOnly from,
        DateOnly to,
        CancellationToken ct = default
    );
}

/// <summary>
/// La fuente cubre el par pero no el rango de fechas pedido (ej. sin API key, sólo trae la
/// cotización de hoy). Se distingue de "no lo cubre en absoluto" (<see cref="Supports"/> false).
/// </summary>
public sealed class ExchangeRateSourceRangeNotSupportedException(string message)
    : Exception(message);
