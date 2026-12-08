using System.Text;
using Pricing.Domain.Repositories;
using Setup.Application.Sync;

namespace Pricing.Application.ExchangeRates.Sync;

public sealed record ExchangeRateSyncDiff(
    int Created,
    int Updated,
    int Unchanged,
    string Fingerprint
);

/// <summary>
/// Igual que CurrencyCatalogDiffCalculator del lado de Catalog: la huella se calcula sobre el
/// snapshot de la fuente (las cotizaciones traídas), no sobre el diff contra la base.
/// </summary>
public static class ExchangeRateSyncDiffCalculator
{
    public static async Task<ExchangeRateSyncDiff> ComputeAsync(
        IReadOnlyList<ExchangeRateSourceQuote> quotes,
        Guid usdId,
        Guid penId,
        IExchangeRateRepository exchangeRates,
        CancellationToken ct
    )
    {
        var fingerprint = ComputeFingerprint(quotes);

        var created = 0;
        var updated = 0;
        var unchanged = 0;

        foreach (var quote in quotes)
        {
            var existing = await exchangeRates.GetByDateAndPairAsync(
                quote.RateDate,
                usdId,
                penId,
                ct
            );

            if (existing is null)
            {
                created++;
                continue;
            }

            if (existing.BuyRate != quote.BuyRate || existing.SellRate != quote.SellRate)
                updated++;
            else
                unchanged++;
        }

        return new ExchangeRateSyncDiff(created, updated, unchanged, fingerprint);
    }

    public static string ComputeFingerprint(IReadOnlyList<ExchangeRateSourceQuote> quotes)
    {
        var canonical = new StringBuilder();
        foreach (var quote in quotes.OrderBy(x => x.RateDate))
        {
            canonical
                .Append(quote.RateDate.ToString("O"))
                .Append('|')
                .Append(quote.BuyRate)
                .Append('|')
                .Append(quote.SellRate)
                .Append(';');
        }

        return SyncFingerprint.ComputeSha256(canonical.ToString());
    }
}
