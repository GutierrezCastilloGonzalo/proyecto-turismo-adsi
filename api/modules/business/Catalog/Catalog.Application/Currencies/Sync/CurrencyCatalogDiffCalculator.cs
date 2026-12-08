using System.Text;
using Catalog.Domain.Entities;
using Catalog.Domain.Repositories;
using Setup.Application.Sync;

namespace Catalog.Application.Currencies.Sync;

public sealed record CurrencyCatalogDiff(
    int Created,
    int Updated,
    int MarkedWithdrawn,
    int Unchanged,
    int NeedsReview,
    string Fingerprint,
    IReadOnlyList<string> SampleChangedCodes
);

/// <summary>
/// Calcula el diff entre lo que trae la fuente ISO 4217 y lo que hay en catalog.currencies, y la
/// huella SHA-256 de la fuente (no del diff) — así preview y apply comparan el mismo snapshot de
/// origen sin importar qué haya cambiado en la base entre medio.
/// </summary>
public static class CurrencyCatalogDiffCalculator
{
    private const int SampleLimit = 20;

    public static async Task<CurrencyCatalogDiff> ComputeAsync(
        IReadOnlyList<CurrencyCatalogEntry> fetched,
        ICurrencyRepository currencies,
        CancellationToken ct
    )
    {
        var fingerprint = ComputeFingerprint(fetched);
        var fetchedByCode = fetched.ToDictionary(x => x.Code, StringComparer.OrdinalIgnoreCase);

        var existing = await currencies.FindAllUnfilteredAsync(ct);
        var existingByCode = existing.ToDictionary(x => x.Code, StringComparer.OrdinalIgnoreCase);

        var created = 0;
        var updated = 0;
        var unchanged = 0;
        var needsReview = 0;
        var sample = new List<string>();

        foreach (var entry in fetched)
        {
            if (!existingByCode.TryGetValue(entry.Code, out var current))
            {
                created++;
                needsReview++; // CreateFromOfficial siempre arranca en revisión.
                if (sample.Count < SampleLimit)
                    sample.Add($"+{entry.Code}");
                continue;
            }

            var wouldChange =
                !string.Equals(current.OfficialName, entry.OfficialName, StringComparison.Ordinal)
                || !string.Equals(current.NumericCode, entry.NumericCode, StringComparison.Ordinal)
                || current.MinorUnitDigits != entry.MinorUnitDigits
                || current.Classification != entry.Classification
                || current.IsoStatus != IsoCurrencyStatus.Current;

            if (wouldChange)
            {
                updated++;
                if (sample.Count < SampleLimit)
                    sample.Add($"~{entry.Code}");
            }
            else
            {
                unchanged++;
            }
        }

        // Monedas que antes vinieron del sync (IsoStatus != Unknown) y ya no están en la fuente:
        // se consideran retiradas. Las creadas a mano (IsoStatus == Unknown) nunca se tocan.
        var markedWithdrawn = existing.Count(x =>
            x.IsoStatus != IsoCurrencyStatus.Unknown
            && x.IsoStatus != IsoCurrencyStatus.Withdrawn
            && !fetchedByCode.ContainsKey(x.Code)
        );

        return new CurrencyCatalogDiff(
            created,
            updated,
            markedWithdrawn,
            unchanged,
            needsReview,
            fingerprint,
            sample
        );
    }

    public static string ComputeFingerprint(IReadOnlyList<CurrencyCatalogEntry> fetched)
    {
        var canonical = new StringBuilder();
        foreach (var entry in fetched.OrderBy(x => x.Code, StringComparer.OrdinalIgnoreCase))
        {
            canonical
                .Append(entry.Code)
                .Append('|')
                .Append(entry.OfficialName)
                .Append('|')
                .Append(entry.NumericCode)
                .Append('|')
                .Append(entry.MinorUnitDigits)
                .Append('|')
                .Append(entry.Classification)
                .Append(';');
        }

        return SyncFingerprint.ComputeSha256(canonical.ToString());
    }
}
