using Setup.Domain.Entities;
using Setup.Domain.Events;

namespace Setup.Domain.Outbox;

public sealed class OutboxMessage : BaseEntity
{
    public const int MaxAttemptsDefault = 10;

    public string Type { get; private set; } = null!;
    public string Payload { get; private set; } = null!;
    public DateTimeOffset OccurredAt { get; private set; }
    public DateTimeOffset? ProcessedAt { get; private set; }
    public string? LastError { get; private set; }
    public int Attempts { get; private set; }
    public OutboxMessageStatus Status { get; private set; }
    public DateTimeOffset AvailableAt { get; private set; }
    public DateTimeOffset? LockedUntil { get; private set; }
    public string? LockedBy { get; private set; }
    public string? DeduplicationKey { get; private set; }

    private OutboxMessage() { }

    public static OutboxMessage Create(
        string type,
        string payloadJson,
        string? deduplicationKey = null
    )
    {
        var now = DateTimeOffset.UtcNow;
        return new OutboxMessage
        {
            Type = type,
            Payload = payloadJson,
            OccurredAt = now,
            CreatedAt = now,
            Status = OutboxMessageStatus.Pending,
            AvailableAt = now,
            DeduplicationKey = Truncate(deduplicationKey, 256),
        };
    }

    public void MarkClaimed(string workerId, DateTimeOffset until)
    {
        LockedBy = Truncate(workerId, 128)!;
        LockedUntil = until;
        Status = OutboxMessageStatus.Processing;
    }

    public void ClearClaim()
    {
        LockedBy = null;
        LockedUntil = null;
    }

    public void MarkProcessed()
    {
        ProcessedAt = DateTimeOffset.UtcNow;
        LastError = null;
        Status = OutboxMessageStatus.Succeeded;
        ClearClaim();
    }

    public void MarkAbandoned()
    {
        ProcessedAt = DateTimeOffset.UtcNow;
        Status = OutboxMessageStatus.Dead;
        ClearClaim();
    }

    public void MarkFailed(string error, DateTimeOffset now)
    {
        Attempts++;
        LastError = error.Length > 2000 ? error[..2000] : error;
        Status = OutboxMessageStatus.Failed;
        AvailableAt = NextAvailableAt(Attempts, now);
        ClearClaim();
    }

    public static DateTimeOffset NextAvailableAt(int attemptsAfterFail, DateTimeOffset now)
    {
        var delaySeconds = Math.Min(300, 5 * Math.Pow(2, Math.Max(0, attemptsAfterFail - 1)));
        return now.AddSeconds(delaySeconds);
    }

    private static string? Truncate(string? value, int max) =>
        value is null ? null
        : value.Length <= max ? value
        : value[..max];
}
