using Setup.Domain.Entities;
using Setup.Domain.Sync;

namespace Catalog.Domain.Entities;

/// <summary>Auditoría de una corrida de sync del catálogo ISO 4217 (preview o apply).</summary>
public sealed class CurrencyCatalogSyncRun : BaseEntity
{
    public SyncRunTrigger Trigger { get; private set; }
    public SyncRunMode Mode { get; private set; }
    public SyncRunStatus Status { get; private set; }
    public string SourceUrl { get; private set; } = null!;
    public DateTimeOffset StartedAt { get; private set; }
    public DateTimeOffset? FinishedAt { get; private set; }
    public Guid? RequestedByUserId { get; private set; }
    public string? Fingerprint { get; private set; }

    public int CreatedCount { get; private set; }
    public int UpdatedCount { get; private set; }
    public int MarkedWithdrawnCount { get; private set; }
    public int UnchangedCount { get; private set; }
    public int NeedsReviewCount { get; private set; }
    public int InvalidCount { get; private set; }

    public string? ErrorSummary { get; private set; }

    private CurrencyCatalogSyncRun() { }

    public static CurrencyCatalogSyncRun Start(
        SyncRunTrigger trigger,
        SyncRunMode mode,
        string sourceUrl,
        Guid? requestedByUserId
    ) =>
        new()
        {
            Trigger = trigger,
            Mode = mode,
            Status = SyncRunStatus.Running,
            SourceUrl = sourceUrl,
            StartedAt = DateTimeOffset.UtcNow,
            RequestedByUserId = requestedByUserId,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
        };

    public void SetSourceUrl(string sourceUrl) => SourceUrl = sourceUrl;

    public void CompleteAsPreview(
        string fingerprint,
        int created,
        int updated,
        int markedWithdrawn,
        int unchanged,
        int needsReview,
        int invalid
    )
    {
        Status = SyncRunStatus.PreviewReady;
        Fingerprint = fingerprint;
        CreatedCount = created;
        UpdatedCount = updated;
        MarkedWithdrawnCount = markedWithdrawn;
        UnchangedCount = unchanged;
        NeedsReviewCount = needsReview;
        InvalidCount = invalid;
        FinishedAt = DateTimeOffset.UtcNow;
    }

    public void CompleteAsApplied(
        string fingerprint,
        int created,
        int updated,
        int markedWithdrawn,
        int unchanged,
        int needsReview,
        int invalid
    )
    {
        Status = SyncRunStatus.Applied;
        Fingerprint = fingerprint;
        CreatedCount = created;
        UpdatedCount = updated;
        MarkedWithdrawnCount = markedWithdrawn;
        UnchangedCount = unchanged;
        NeedsReviewCount = needsReview;
        InvalidCount = invalid;
        FinishedAt = DateTimeOffset.UtcNow;
    }

    public void Fail(string errorSummary)
    {
        Status = SyncRunStatus.Failed;
        ErrorSummary = errorSummary;
        FinishedAt = DateTimeOffset.UtcNow;
    }
}
