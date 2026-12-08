using System.Text.Json;
using Microsoft.Extensions.Options;
using Pricing.Application.ExchangeRates.Sync;

namespace Pricing.Infrastructure.ExchangeRates.Sync;

/// <summary>
/// Fuente gratuita ExchangeRate-API. Sin <see cref="ExchangeRateApiSettings.ApiKey"/> usa el
/// espejo sin autenticación open.er-api.com, que sólo da la cotización de HOY (no rango
/// histórico) — pedir un rango que no sea "hoy" tira
/// <see cref="ExchangeRateSourceRangeNotSupportedException"/>. Con una key de un plan pago,
/// usa el endpoint histórico por día (un fetch por cada día del rango). Una sola tasa
/// mid-market por día, igual que Frankfurter: se guarda como BuyRate == SellRate.
/// </summary>
public sealed class ExchangeRateApiSource(
    HttpClient http,
    IOptions<ExchangeRateApiSettings> options
) : IExchangeRateSource
{
    public string Name => "ExchangeRate-API";

    public bool Supports(string baseCurrencyCode, string targetCurrencyCode) =>
        IsValidCode(baseCurrencyCode)
        && IsValidCode(targetCurrencyCode)
        && !string.Equals(baseCurrencyCode, targetCurrencyCode, StringComparison.OrdinalIgnoreCase);

    public async Task<ExchangeRateFetchResult> FetchAsync(
        string baseCurrencyCode,
        string targetCurrencyCode,
        DateOnly from,
        DateOnly to,
        CancellationToken ct = default
    )
    {
        var apiKey = options.Value.ApiKey;
        var baseCode = baseCurrencyCode.ToUpperInvariant();
        var targetCode = targetCurrencyCode.ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(apiKey))
            return await FetchLatestOnlyAsync(baseCode, targetCode, to, ct);

        return await FetchHistoricalRangeAsync(apiKey, baseCode, targetCode, from, to, ct);
    }

    private async Task<ExchangeRateFetchResult> FetchLatestOnlyAsync(
        string baseCode,
        string targetCode,
        DateOnly to,
        CancellationToken ct
    )
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (to != today)
            throw new ExchangeRateSourceRangeNotSupportedException(
                "Sin API key, ExchangeRate-API sólo trae la cotización de hoy — configurá una "
                    + "key de un plan pago para traer un rango histórico."
            );

        var url = $"https://open.er-api.com/v6/latest/{baseCode}";
        var rate = await FetchRateAsync(url, "rates", targetCode, ct);
        return new ExchangeRateFetchResult([new ExchangeRateSourceQuote(today, rate, rate)], url);
    }

    private async Task<ExchangeRateFetchResult> FetchHistoricalRangeAsync(
        string apiKey,
        string baseCode,
        string targetCode,
        DateOnly from,
        DateOnly to,
        CancellationToken ct
    )
    {
        var quotes = new List<ExchangeRateSourceQuote>();
        string? lastUrl = null;

        for (var date = from; date <= to; date = date.AddDays(1))
        {
            var url =
                $"https://v6.exchangerate-api.com/v6/{apiKey}/history/{baseCode}/"
                + $"{date.Year}/{date.Month}/{date.Day}";
            lastUrl = url;

            var rate = await FetchRateAsync(url, "conversion_rates", targetCode, ct);
            quotes.Add(new ExchangeRateSourceQuote(date, rate, rate));
        }

        return new ExchangeRateFetchResult(quotes, lastUrl ?? string.Empty);
    }

    private async Task<decimal> FetchRateAsync(
        string url,
        string ratesPropertyName,
        string targetCode,
        CancellationToken ct
    )
    {
        using var response = await http.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);

        var result = doc.RootElement.GetProperty("result").GetString();
        if (!string.Equals(result, "success", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"ExchangeRate-API devolvió un error: {json}");

        var rates = doc.RootElement.GetProperty(ratesPropertyName);
        if (!rates.TryGetProperty(targetCode, out var rateElement))
            throw new InvalidOperationException(
                $"ExchangeRate-API no tiene tasa para {targetCode}."
            );

        return rateElement.GetDecimal();
    }

    private static bool IsValidCode(string code) =>
        code.Length == 3 && code.All(char.IsAsciiLetter);
}
