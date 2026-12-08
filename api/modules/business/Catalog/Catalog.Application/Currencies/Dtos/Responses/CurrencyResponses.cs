namespace Catalog.Application.Currencies.Dtos;

/// <summary>
/// Name es nullable a propósito: se resuelve contra i18n.entity_translations en AdminLocale ('es').
/// OfficialName es el nombre oficial ISO (inglés), sólo lo escribe el sync o el alta manual.
/// </summary>
public sealed record CurrencyResponse(
    Guid Id,
    string Code,
    string? Name,
    string OfficialName,
    string Symbol,
    string? NumericCode,
    byte? MinorUnitDigits,
    string IsoStatus,
    string Classification,
    bool IsSalesEnabled,
    bool NeedsReview,
    DateTimeOffset? LastSyncedAt,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    DateTimeOffset? DeletedAt
);

public sealed record MessageResponse(string Message);
