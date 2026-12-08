using Catalog.Domain.Entities;

namespace Catalog.Application.Currencies.Sync;

public sealed record CurrencyCatalogEntry(
    string Code,
    string OfficialName,
    string? NumericCode,
    byte? MinorUnitDigits,
    IsoCurrencyClassification Classification
);

public sealed record CurrencyCatalogFetchResult(
    IReadOnlyList<CurrencyCatalogEntry> Entries,
    string SourceUrl
);

/// <summary>Fuente oficial ISO 4217 (lista de monedas vigentes). Implementación real: SIX Interbank Clearing.</summary>
public interface ICurrencyCatalogSource
{
    Task<CurrencyCatalogFetchResult> FetchAsync(CancellationToken ct = default);
}
