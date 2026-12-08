namespace Pricing.Application.ExchangeRates.Sync.Dtos.Responses;

/// <summary>Cotización que el preview va a guardar, para poder mostrar la tasa antes de confirmar.</summary>
public sealed record ExchangeRateSyncQuoteResponse(
    DateOnly RateDate,
    decimal BuyRate,
    decimal SellRate
);

public sealed record ExchangeRateSyncPreviewResponse(
    DateOnly FromDate,
    DateOnly ToDate,
    int Created,
    int Updated,
    int Unchanged,
    string Fingerprint,
    IReadOnlyList<ExchangeRateSyncQuoteResponse>? Quotes = null
);

public sealed record ExchangeRateSyncRunResponse(
    Guid Id,
    string Trigger,
    string Mode,
    string Status,
    string SourceName,
    string SourceUrl,
    Guid BaseCurrencyId,
    Guid TargetCurrencyId,
    DateOnly FromDate,
    DateOnly ToDate,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    Guid? RequestedByUserId,
    string? Fingerprint,
    int CreatedCount,
    int UpdatedCount,
    int UnchangedCount,
    string? ErrorSummary
);
