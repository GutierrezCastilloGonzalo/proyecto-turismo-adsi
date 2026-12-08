using System.Globalization;
using System.Text.Json;
using Pricing.Application.ExchangeRates.Sync;

namespace Pricing.Infrastructure.ExchangeRates.Sync;

/// <summary>
/// Fuente oficial: BCRP (Banco Central de Reserva del Perú), API pública de series estadísticas,
/// series PD04637PD (TC Interbancario compra) y PD04638PD (TC Interbancario venta), S/ por US$.
/// Sin API key. Sólo cubre USD/PEN — el BCRP no publica otros pares; para el resto, ver
/// <c>FrankfurterExchangeRateSource</c> y <c>ExchangeRateApiSource</c>. Es la fuente de mayor
/// prioridad para USD/PEN: da compra/venta real, no una tasa mid-market como las otras dos.
/// </summary>
public sealed class BcrpExchangeRateSource(HttpClient http) : IExchangeRateSource
{
    private const string SeriesCodes = "PD04637PD-PD04638PD";
    private const long MaxResponseBytes = 5 * 1024 * 1024;
    private const int MaxAttempts = 3;

    public string Name => "BCRP";

    public bool Supports(string baseCurrencyCode, string targetCurrencyCode) =>
        string.Equals(baseCurrencyCode, "USD", StringComparison.OrdinalIgnoreCase)
        && string.Equals(targetCurrencyCode, "PEN", StringComparison.OrdinalIgnoreCase);

    public Task<ExchangeRateFetchResult> FetchAsync(
        string baseCurrencyCode,
        string targetCurrencyCode,
        DateOnly from,
        DateOnly to,
        CancellationToken ct = default
    )
    {
        if (!Supports(baseCurrencyCode, targetCurrencyCode))
            throw new InvalidOperationException(
                $"BCRP no cubre el par {baseCurrencyCode}/{targetCurrencyCode}."
            );

        return FetchUsdPenAsync(from, to, ct);
    }

    // El BCRP abrevia los meses en español a su manera ("Set", no "Sep") — un lookup manual evita
    // depender de que la cultura es-PE/es-ES del runtime coincida exactamente.
    private static readonly Dictionary<string, int> MonthAbbreviations = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        ["Ene"] = 1,
        ["Feb"] = 2,
        ["Mar"] = 3,
        ["Abr"] = 4,
        ["May"] = 5,
        ["Jun"] = 6,
        ["Jul"] = 7,
        ["Ago"] = 8,
        ["Set"] = 9,
        ["Oct"] = 10,
        ["Nov"] = 11,
        ["Dic"] = 12,
    };

    private async Task<ExchangeRateFetchResult> FetchUsdPenAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken ct
    )
    {
        var url =
            $"https://estadisticas.bcrp.gob.pe/estadisticas/series/api/{SeriesCodes}/json/"
            + $"{from.Year}-{from.Month}-{from.Day}/{to.Year}-{to.Month}-{to.Day}/esp";

        var quotes = await FetchAndParseWithRetryAsync(url, ct);
        return new ExchangeRateFetchResult(quotes, url);
    }

    /// <summary>
    /// El BCRP a veces responde con una página de bloqueo/challenge en vez del JSON (visto en vivo:
    /// HTML con script ofuscado, típico de un WAF reaccionando a pedidos seguidos) — eso NO es un
    /// fallo de transporte (la respuesta es 200 igual), así que el parseo también entra en el
    /// retry, no sólo el fetch.
    /// </summary>
    private async Task<IReadOnlyList<ExchangeRateSourceQuote>> FetchAndParseWithRetryAsync(
        string url,
        CancellationToken ct
    )
    {
        Exception? lastError = null;

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                using var response = await http.GetAsync(
                    url,
                    HttpCompletionOption.ResponseHeadersRead,
                    ct
                );
                response.EnsureSuccessStatusCode();

                var contentLength = response.Content.Headers.ContentLength;
                if (contentLength is > MaxResponseBytes)
                    throw new InvalidOperationException(
                        "La respuesta del BCRP excede el tamaño máximo permitido."
                    );

                var json = await response.Content.ReadAsStringAsync(ct);
                if (json.Length > MaxResponseBytes)
                    throw new InvalidOperationException(
                        "La respuesta del BCRP excede el tamaño máximo permitido."
                    );

                return ParseQuotes(json);
            }
            catch (Exception ex) when (attempt < MaxAttempts)
            {
                lastError = ex;
                var delayMs = (int)(200 * Math.Pow(2, attempt - 1)) + Random.Shared.Next(50, 200);
                await Task.Delay(delayMs, ct);
            }
        }

        throw new InvalidOperationException(
            $"No se pudo obtener el tipo de cambio del BCRP tras {MaxAttempts} intentos.",
            lastError
        );
    }

    private static IReadOnlyList<ExchangeRateSourceQuote> ParseQuotes(string rawResponse)
    {
        using var doc = JsonDocument.Parse(ExtractJsonObject(rawResponse));
        var periods = doc.RootElement.GetProperty("periods");

        var quotes = new List<ExchangeRateSourceQuote>();
        foreach (var period in periods.EnumerateArray())
        {
            var name = period.GetProperty("name").GetString();
            var values = period.GetProperty("values");
            if (values.GetArrayLength() < 2)
                continue;

            var buyRaw = values[0].GetString();
            var sellRaw = values[1].GetString();

            // "n.d." marca días no hábiles (fin de semana/feriado) — se descartan, no se
            // interpretan como 0.
            if (
                string.IsNullOrWhiteSpace(name)
                || string.IsNullOrWhiteSpace(buyRaw)
                || string.IsNullOrWhiteSpace(sellRaw)
                || buyRaw == "n.d."
                || sellRaw == "n.d."
            )
                continue;

            if (!TryParseBcrpDate(name, out var rateDate))
                continue;

            if (
                !decimal.TryParse(
                    buyRaw,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out var buyRate
                )
                || !decimal.TryParse(
                    sellRaw,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out var sellRate
                )
            )
                continue;

            // El BCRP publica con muchos más decimales de los que "dec" en config.series sugiere
            // (cosmético); redondeamos recién acá, a la precisión de la columna (12,6).
            quotes.Add(
                new ExchangeRateSourceQuote(
                    rateDate,
                    Math.Round(buyRate, 6),
                    Math.Round(sellRate, 6)
                )
            );
        }

        return quotes;
    }

    /// <summary>
    /// El BCRP a veces devuelve, después del JSON válido, un aviso de PHP en HTML (bug conocido de
    /// su lado, no siempre reproducible) — se extrae sólo el objeto JSON de nivel superior contando
    /// llaves, en vez de confiar en que la respuesta completa sea JSON puro.
    /// </summary>
    private static string ExtractJsonObject(string rawResponse)
    {
        var start = rawResponse.IndexOf('{');
        if (start < 0)
            throw new InvalidOperationException("La respuesta del BCRP no contiene JSON.");

        var depth = 0;
        var insideString = false;
        var escaped = false;

        for (var i = start; i < rawResponse.Length; i++)
        {
            var c = rawResponse[i];

            if (insideString)
            {
                if (escaped)
                    escaped = false;
                else if (c == '\\')
                    escaped = true;
                else if (c == '"')
                    insideString = false;
                continue;
            }

            switch (c)
            {
                case '"':
                    insideString = true;
                    break;
                case '{':
                    depth++;
                    break;
                case '}':
                    depth--;
                    if (depth == 0)
                        return rawResponse[start..(i + 1)];
                    break;
            }
        }

        throw new InvalidOperationException("La respuesta del BCRP tiene un JSON incompleto.");
    }

    private static bool TryParseBcrpDate(string name, out DateOnly rateDate)
    {
        rateDate = default;

        // Formato "DD.Mmm.YY", p. ej. "03.Set.26".
        var parts = name.Split('.');
        if (parts.Length != 3)
            return false;

        if (
            !int.TryParse(parts[0], out var day)
            || !MonthAbbreviations.TryGetValue(parts[1], out var month)
            || !int.TryParse(parts[2], out var yearSuffix)
        )
            return false;

        var year = 2000 + yearSuffix;
        try
        {
            rateDate = new DateOnly(year, month, day);
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }
}
