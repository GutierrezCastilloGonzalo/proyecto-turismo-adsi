using Pricing.Domain.Repositories;
using Setup.Domain.Exceptions;

namespace Pricing.Application.Shared.Services;

public sealed record CurrencyConversionResult(
    decimal ConvertedAmount,
    decimal? ExchangeRateUsed,
    DateOnly? RateDate,
    /// <summary>La tasa tal como está guardada (sin invertir ni redondear), para mostrarla.</summary>
    decimal? QuotedRate = null,
    /// <summary>true si la tasa guardada es destino→origen (se usó invertida).</summary>
    bool QuotedIsInverse = false
);

public interface ICurrencyConversionService
{
    Task<CurrencyConversionResult> ConvertAsync(
        decimal amount,
        Guid sourceCurrencyId,
        Guid targetCurrencyId,
        DateOnly asOfDate,
        string? sourceCurrencyCode = null,
        string? targetCurrencyCode = null,
        CancellationToken ct = default
    );
}

public sealed class CurrencyConversionService(IExchangeRateRepository exchangeRates)
    : ICurrencyConversionService
{
    public async Task<CurrencyConversionResult> ConvertAsync(
        decimal amount,
        Guid sourceCurrencyId,
        Guid targetCurrencyId,
        DateOnly asOfDate,
        string? sourceCurrencyCode = null,
        string? targetCurrencyCode = null,
        CancellationToken ct = default
    )
    {
        if (sourceCurrencyId == targetCurrencyId)
            return new CurrencyConversionResult(amount, null, null);

        // Buscar tipo de cambio directo para la fecha o el más reciente disponible
        var directRate = await exchangeRates.GetLatestAsync(
            baseCurrencyId: sourceCurrencyId,
            targetCurrencyId: targetCurrencyId,
            upToDate: asOfDate,
            ct: ct
        );

        if (directRate is not null)
        {
            var converted = Math.Round(amount * directRate.SellRate, 2);
            return new CurrencyConversionResult(
                converted,
                directRate.SellRate,
                directRate.RateDate,
                directRate.SellRate,
                false
            );
        }

        // Buscar tipo de cambio inverso
        var inverseRate = await exchangeRates.GetLatestAsync(
            baseCurrencyId: targetCurrencyId,
            targetCurrencyId: sourceCurrencyId,
            upToDate: asOfDate,
            ct: ct
        );

        if (inverseRate is not null && inverseRate.BuyRate > 0)
        {
            var rateFactor = 1m / inverseRate.BuyRate;
            var converted = Math.Round(amount * rateFactor, 2);
            return new CurrencyConversionResult(
                converted,
                Math.Round(rateFactor, 4),
                inverseRate.RateDate,
                inverseRate.BuyRate,
                true
            );
        }

        var sourceLabel = sourceCurrencyCode ?? sourceCurrencyId.ToString();
        var targetLabel = targetCurrencyCode ?? targetCurrencyId.ToString();
        throw new ConflictException(
            $"No se encontró tasa de cambio histórica o vigente entre {sourceLabel} y {targetLabel} para la fecha {asOfDate:yyyy-MM-dd}."
        );
    }
}
