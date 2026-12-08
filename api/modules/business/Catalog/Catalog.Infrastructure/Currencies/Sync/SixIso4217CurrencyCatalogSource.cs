using System.Xml;
using Catalog.Application.Currencies.Sync;
using Catalog.Domain.Entities;

namespace Catalog.Infrastructure.Currencies.Sync;

/// <summary>
/// Fuente oficial: SIX Interbank Clearing, mantenedor de la lista ISO 4217 (List One = monedas
/// vigentes). Sólo se usa este host — nunca una URL provista por el caller (SSRF).
/// </summary>
public sealed class SixIso4217CurrencyCatalogSource(HttpClient http) : ICurrencyCatalogSource
{
    private const string SourceUrl =
        "https://www.six-group.com/dam/download/financial-information/data-center/iso-currrency/lists/list-one.xml";

    private const long MaxResponseBytes = 10 * 1024 * 1024;
    private const int MaxAttempts = 3;

    private static readonly HashSet<string> PreciousMetalCodes = ["XAU", "XAG", "XPD", "XPT"];

    public async Task<CurrencyCatalogFetchResult> FetchAsync(CancellationToken ct = default)
    {
        var xml = await FetchXmlWithRetryAsync(ct);
        var entries = ParseListOne(xml);
        return new CurrencyCatalogFetchResult(entries, SourceUrl);
    }

    private async Task<string> FetchXmlWithRetryAsync(CancellationToken ct)
    {
        Exception? lastError = null;

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                using var response = await http.GetAsync(
                    SourceUrl,
                    HttpCompletionOption.ResponseHeadersRead,
                    ct
                );
                response.EnsureSuccessStatusCode();

                var contentLength = response.Content.Headers.ContentLength;
                if (contentLength is > MaxResponseBytes)
                    throw new InvalidOperationException(
                        "La respuesta de la fuente ISO 4217 excede el tamaño máximo permitido."
                    );

                await using var stream = await response.Content.ReadAsStreamAsync(ct);
                using var limited = new StreamReader(stream);
                var xml = await limited.ReadToEndAsync(ct);

                if (xml.Length > MaxResponseBytes)
                    throw new InvalidOperationException(
                        "La respuesta de la fuente ISO 4217 excede el tamaño máximo permitido."
                    );

                return xml;
            }
            catch (Exception ex) when (attempt < MaxAttempts)
            {
                lastError = ex;
                var delayMs = (int)(200 * Math.Pow(2, attempt - 1)) + Random.Shared.Next(50, 200);
                await Task.Delay(delayMs, ct);
            }
        }

        throw new InvalidOperationException(
            $"No se pudo obtener el catálogo ISO 4217 tras {MaxAttempts} intentos.",
            lastError
        );
    }

    private static IReadOnlyList<CurrencyCatalogEntry> ParseListOne(string xml)
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
        };

        using var stringReader = new StringReader(xml);
        using var reader = XmlReader.Create(stringReader, settings);

        var doc = new XmlDocument { XmlResolver = null };
        doc.Load(reader);

        var byCode = new Dictionary<string, CurrencyCatalogEntry>(StringComparer.OrdinalIgnoreCase);
        var entryNodes = doc.SelectNodes("//CcyNtry");
        if (entryNodes is null)
            return [];

        foreach (XmlNode node in entryNodes)
        {
            var code = node.SelectSingleNode("Ccy")?.InnerText?.Trim();
            if (string.IsNullOrWhiteSpace(code) || code.Length != 3)
                continue; // "No universal currency" y similares no traen código.

            if (byCode.ContainsKey(code))
                continue; // varios países comparten moneda (p. ej. EUR); nos quedamos con la primera.

            var nameNode = node.SelectSingleNode("CcyNm");
            var officialName = nameNode?.InnerText?.Trim();
            if (string.IsNullOrWhiteSpace(officialName))
                continue;

            var isFund = string.Equals(
                nameNode?.Attributes?["IsFund"]?.Value,
                "true",
                StringComparison.OrdinalIgnoreCase
            );

            var numericCode = node.SelectSingleNode("CcyNbr")?.InnerText?.Trim();
            var minorUnitsRaw = node.SelectSingleNode("CcyMnrUnts")?.InnerText?.Trim();
            byte? minorUnitDigits = byte.TryParse(minorUnitsRaw, out var parsed) ? parsed : null; // "N.A." queda null a propósito.

            var classification = ClassifyEntry(code, isFund);

            byCode[code] = new CurrencyCatalogEntry(
                code.ToUpperInvariant(),
                officialName,
                string.IsNullOrWhiteSpace(numericCode) ? null : numericCode,
                minorUnitDigits,
                classification
            );
        }

        return byCode.Values.ToList();
    }

    private static IsoCurrencyClassification ClassifyEntry(string code, bool isFund)
    {
        if (isFund)
            return IsoCurrencyClassification.Fund;
        if (PreciousMetalCodes.Contains(code.ToUpperInvariant()))
            return IsoCurrencyClassification.PreciousMetal;
        if (code.StartsWith('X'))
            return IsoCurrencyClassification.Special;
        return IsoCurrencyClassification.Currency;
    }
}
