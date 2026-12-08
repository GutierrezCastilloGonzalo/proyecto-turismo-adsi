using Pricing.Domain.Repositories;

namespace Sales.Application.Dashboard.Services;

public sealed class SalesDashboardCurrencyHelper(IExchangeRateRepository exchangeRates)
{
    public async Task<decimal> ConvertAmountAsync(
        decimal amount,
        string sourceCurrency,
        string? targetCurrency,
        string? rateSource,
        decimal? manualRate,
        DateOnly? asOfDate,
        CancellationToken ct = default
    )
    {
        if (amount == 0m)
            return 0m;

        if (
            string.IsNullOrWhiteSpace(targetCurrency)
            || targetCurrency.Equals("original", StringComparison.OrdinalIgnoreCase)
            || sourceCurrency.Equals(targetCurrency, StringComparison.OrdinalIgnoreCase)
        )
        {
            return amount;
        }

        if (
            rateSource != null
            && rateSource.Equals("manual", StringComparison.OrdinalIgnoreCase)
            && manualRate.HasValue
            && manualRate.Value > 0
        )
        {
            if (
                sourceCurrency.Equals("PEN", StringComparison.OrdinalIgnoreCase)
                && targetCurrency.Equals("USD", StringComparison.OrdinalIgnoreCase)
            )
            {
                return Math.Round(amount / manualRate.Value, 2);
            }

            return Math.Round(amount * manualRate.Value, 2);
        }

        DateOnly? lookupDate =
            rateSource != null
            && rateSource.Equals("historical", StringComparison.OrdinalIgnoreCase)
                ? asOfDate
                : null;

        // Intentar par directo: source -> target
        var rate = await exchangeRates.GetLatestAsync(
            baseCurrencyCode: sourceCurrency,
            targetCurrencyCode: targetCurrency,
            upToDate: lookupDate,
            ct: ct
        );

        if (rate != null)
        {
            return Math.Round(amount * rate.SellRate, 2);
        }

        // Intentar par inverso: target -> source
        var inverseRate = await exchangeRates.GetLatestAsync(
            baseCurrencyCode: targetCurrency,
            targetCurrencyCode: sourceCurrency,
            upToDate: lookupDate,
            ct: ct
        );

        if (inverseRate != null && inverseRate.BuyRate > 0)
        {
            return Math.Round(amount / inverseRate.BuyRate, 2);
        }

        // Fallback: Si no se encuentra tasa, devolver monto original
        return amount;
    }
}
