using System.Globalization;
using System.Text.Json;
using Pricing.Application.ExchangeRates.Sync;

namespace Pricing.Infrastructure.ExchangeRates.Sync;

/// <summary>
/// Fuente gratuita, sin API key: api.frankfurter.app, datos del Banco Central Europeo. Da una
/// sola tasa mid-market por día (no compra/venta separada, a diferencia del BCRP) — se guarda
/// como BuyRate == SellRate, decisión explícita para no inventar un spread que no existe.
/// Cubre sólo las divisas que el BCE publica: no incluye PEN ni la mayoría de monedas
/// latinoamericanas.
/// </summary>
public sealed class FrankfurterExchangeRateSource(HttpClient http) : IExchangeRateSource
{
    // Divisas que cubre Frankfurter (espejo del BCE), sin PEN. Lista estática: el BCE no agrega
    // divisas nuevas seguido, y una llamada de red extra sólo para validar el par sería
    // desperdicio en el camino caliente de "¿qué fuente uso?".
    private static readonly HashSet<string> SupportedCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "AUD",
        "BGN",
        "BRL",
        "CAD",
        "CHF",
        "CNY",
        "CZK",
        "DKK",
        "EUR",
        "GBP",
        "HKD",
        "HUF",
        "IDR",
        "ILS",
        "INR",
        "ISK",
        "JPY",
        "KRW",
        "MXN",
        "MYR",
        "NOK",
        "NZD",
        "PHP",
        "PLN",
        "RON",
        "SEK",
        "SGD",
        "THB",
        "TRY",
        "USD",
        "ZAR",
    };

    public string Name => "Frankfurter";

    public bool Supports(string baseCurrencyCode, string targetCurrencyCode) =>
        !string.Equals(baseCurrencyCode, targetCurrencyCode, StringComparison.OrdinalIgnoreCase)
        && SupportedCodes.Contains(baseCurrencyCode)
        && SupportedCodes.Contains(targetCurrencyCode);

    public async Task<ExchangeRateFetchResult> FetchAsync(
        string baseCurrencyCode,
        string targetCurrencyCode,
        DateOnly from,
        DateOnly to,
        CancellationToken ct = default
    )
    {
        var baseCode = baseCurrencyCode.ToUpperInvariant();
        var targetCode = targetCurrencyCode.ToUpperInvariant();
        var fromText = from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var toText = to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var url =
            $"https://api.frankfurter.app/{fromText}..{toText}?from={baseCode}&to={targetCode}";

        using var response = await http.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(ct);
        var quotes = ParseQuotes(json, targetCode);
        return new ExchangeRateFetchResult(quotes, url);
    }

    private static IReadOnlyList<ExchangeRateSourceQuote> ParseQuotes(
        string rawResponse,
        string targetCode
    )
    {
        using var doc = JsonDocument.Parse(rawResponse);
        var rates = doc.RootElement.GetProperty("rates");

        var quotes = new List<ExchangeRateSourceQuote>();
        foreach (var day in rates.EnumerateObject())
        {
            if (
                !DateOnly.TryParseExact(
                    day.Name,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var rateDate
                )
            )
                continue;

            if (!day.Value.TryGetProperty(targetCode, out var rateElement))
                continue;

            var rate = rateElement.GetDecimal();
            quotes.Add(new ExchangeRateSourceQuote(rateDate, rate, rate));
        }

        return quotes;
    }
}
