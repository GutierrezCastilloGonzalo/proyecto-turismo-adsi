using Setup.Domain.Entities;
using Setup.Domain.Sync;

namespace Pricing.Domain.Entities;

/// <summary>Auditoría de una corrida de sync de tipo de cambio (preview o apply), por par y fuente.</summary>
public sealed class ExchangeRateSyncRun : BaseEntity
{
    public SyncRunTrigger Trigger { get; private set; }
    public SyncRunMode Mode { get; private set; }
    public SyncRunStatus Status { get; private set; }
    public string SourceName { get; private set; } = null!;
    public string SourceUrl { get; private set; } = null!;
    public Guid BaseCurrencyId { get; private set; }
    public Guid TargetCurrencyId { get; private set; }
    public DateOnly FromDate { get; private set; }
    public DateOnly ToDate { get; private set; }
    public DateTimeOffset StartedAt { get; private set; }
    public DateTimeOffset? FinishedAt { get; private set; }
    public Guid? RequestedByUserId { get; private set; }
    public string? Fingerprint { get; private set; }

    public int CreatedCount { get; private set; }
    public int UpdatedCount { get; private set; }
    public int UnchangedCount { get; private set; }

    public string? ErrorSummary { get; private set; }

    private ExchangeRateSyncRun() { }

    public static ExchangeRateSyncRun Start(
        SyncRunTrigger trigger,
        SyncRunMode mode,
        string sourceName,
        Guid baseCurrencyId,
        Guid targetCurrencyId,
        DateOnly fromDate,
        DateOnly toDate,
        Guid? requestedByUserId
    ) =>
        new()
        {
            Trigger = trigger,
            Mode = mode,
            Status = SyncRunStatus.Running,
            SourceName = sourceName,
            SourceUrl = "pending",
            BaseCurrencyId = baseCurrencyId,
            TargetCurrencyId = targetCurrencyId,
            FromDate = fromDate,
            ToDate = toDate,
            StartedAt = DateTimeOffset.UtcNow,
            RequestedByUserId = requestedByUserId,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
        };

    public void SetSourceUrl(string sourceUrl) => SourceUrl = sourceUrl;

    public void CompleteAsPreview(string fingerprint, int created, int updated, int unchanged)
    {
        Status = SyncRunStatus.PreviewReady;
        Fingerprint = fingerprint;
        CreatedCount = created;
        UpdatedCount = updated;
        UnchangedCount = unchanged;
        FinishedAt = DateTimeOffset.UtcNow;
    }

    public void CompleteAsApplied(string fingerprint, int created, int updated, int unchanged)
    {
        Status = SyncRunStatus.Applied;
        Fingerprint = fingerprint;
        CreatedCount = created;
        UpdatedCount = updated;
        UnchangedCount = unchanged;
        FinishedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// La fuente respondió sin cotizaciones (finde/feriado): cierra el run sin contar
    /// filas y sin estado Applied, así <c>GetLatestAppliedAsync</c> lo ignora y el
    /// cursor no avanza. Las fechas auditadas se conservan tal cual se pidieron.
    /// </summary>
    public void CompleteAsNoData(string fingerprint, int unchanged)
    {
        Status = SyncRunStatus.NoData;
        Fingerprint = fingerprint;
        CreatedCount = 0;
        UpdatedCount = 0;
        UnchangedCount = unchanged;
        FinishedAt = DateTimeOffset.UtcNow;
    }

    public void Fail(string errorSummary)
    {
        Status = SyncRunStatus.Failed;
        ErrorSummary = errorSummary;
        FinishedAt = DateTimeOffset.UtcNow;
    }
}
