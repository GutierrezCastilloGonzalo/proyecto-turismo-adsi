namespace Catalog.Application.Currencies.Sync.Dtos.Responses;

public sealed record CurrencyCatalogSyncPreviewResponse(
    int Created,
    int Updated,
    int MarkedWithdrawn,
    int Unchanged,
    int NeedsReview,
    string Fingerprint,
    IReadOnlyList<string> SampleChangedCodes
);

public sealed record CurrencyCatalogSyncRunResponse(
    Guid Id,
    string Trigger,
    string Mode,
    string Status,
    string SourceUrl,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    Guid? RequestedByUserId,
    string? Fingerprint,
    int CreatedCount,
    int UpdatedCount,
    int MarkedWithdrawnCount,
    int UnchangedCount,
    int NeedsReviewCount,
    int InvalidCount,
    string? ErrorSummary
);
