using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Setup.Application.Outbox;
using Setup.Domain.Outbox;
using TourismHub.Infrastructure.Persistence;

namespace TourismHub.Infrastructure.Outbox;

public sealed class OutboxBatchProcessor(
    ApplicationDbContext db,
    IEnumerable<IOutboxMessageHandler> handlers,
    ILogger<OutboxBatchProcessor> logger
)
{
    public static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(5);
    public const int MaxAttempts = OutboxMessage.MaxAttemptsDefault;
    public const int BatchSize = 20;

    private readonly Dictionary<string, IOutboxMessageHandler> _handlers = handlers
        .GroupBy(h => h.MessageType, StringComparer.Ordinal)
        .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

    public async Task<int> ProcessBatchAsync(string workerId, CancellationToken ct = default)
    {
        var batch = await ClaimBatchAsync(workerId, ct);
        if (batch.Count == 0)
            return 0;

        var now = DateTimeOffset.UtcNow;

        foreach (var message in batch)
        {
            if (
                !string.IsNullOrEmpty(message.DeduplicationKey)
                && await AlreadySucceededAsync(message.DeduplicationKey, message.Id, ct)
            )
            {
                logger.LogInformation(
                    "Outbox {Id} tipo {Type} omitido (dedupe {Key} ya Succeeded)",
                    message.Id,
                    message.Type,
                    message.DeduplicationKey
                );
                message.MarkProcessed();
                continue;
            }

            if (!_handlers.TryGetValue(message.Type, out var handler))
            {
                logger.LogWarning(
                    "Sin handler para outbox {Type} ({Id}); intento {Attempt}/{Max}",
                    message.Type,
                    message.Id,
                    message.Attempts + 1,
                    MaxAttempts
                );
                message.MarkFailed("Sin handler registrado para este MessageType.", now);
                if (message.Attempts >= MaxAttempts)
                {
                    message.MarkAbandoned();
                    logger.LogError(
                        "Outbox {Id} tipo {Type} Dead tras {Max} intentos sin handler",
                        message.Id,
                        message.Type,
                        MaxAttempts
                    );
                }

                continue;
            }

            try
            {
                await handler.HandleAsync(message.Payload, ct);
                message.MarkProcessed();
                logger.LogInformation(
                    "Outbox {Id} tipo {Type} Succeeded (intentos={Attempts})",
                    message.Id,
                    message.Type,
                    message.Attempts
                );
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Fallo outbox {Id} tipo {Type}", message.Id, message.Type);
                message.MarkFailed(ex.Message, now);
                if (message.Attempts >= MaxAttempts)
                {
                    message.MarkAbandoned();
                    logger.LogError(
                        "Outbox {Id} tipo {Type} Dead tras {Max} fallos",
                        message.Id,
                        message.Type,
                        MaxAttempts
                    );
                }
            }
        }

        await db.SaveChangesAsync(ct);
        return batch.Count;
    }

    private Task<bool> AlreadySucceededAsync(
        string deduplicationKey,
        Guid excludeId,
        CancellationToken ct
    ) =>
        db.Set<OutboxMessage>()
            .AsNoTracking()
            .AnyAsync(
                m =>
                    m.DeduplicationKey == deduplicationKey
                    && m.Status == OutboxMessageStatus.Succeeded
                    && m.Id != excludeId,
                ct
            );

    private async Task<List<OutboxMessage>> ClaimBatchAsync(string workerId, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var until = now.Add(LockDuration);

        if (IsInMemory(db))
        {
            var batch = await db.Set<OutboxMessage>()
                .Where(m =>
                    m.ProcessedAt == null
                    && m.Status != OutboxMessageStatus.Dead
                    && m.Status != OutboxMessageStatus.Succeeded
                    && m.Attempts < MaxAttempts
                    && m.AvailableAt <= now
                    && (m.LockedUntil == null || m.LockedUntil < now)
                )
                .OrderBy(m => m.OccurredAt)
                .Take(BatchSize)
                .ToListAsync(ct);

            foreach (var message in batch)
                message.MarkClaimed(workerId, until);

            if (batch.Count > 0)
                await db.SaveChangesAsync(ct);

            return batch;
        }

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var claimed = await db.Set<OutboxMessage>()
            .FromSql(
                $"""
                SELECT *
                FROM setup.outbox_messages
                WHERE "ProcessedAt" IS NULL
                  AND "Status" IN ('Pending', 'Failed')
                  AND "Attempts" < {MaxAttempts}
                  AND "IsActive" = TRUE
                  AND "AvailableAt" <= {now}
                  AND ("LockedUntil" IS NULL OR "LockedUntil" < {now})
                ORDER BY "OccurredAt"
                LIMIT {BatchSize}
                FOR UPDATE SKIP LOCKED
                """
            )
            .IgnoreQueryFilters()
            .AsTracking()
            .ToListAsync(ct);

        foreach (var message in claimed)
            message.MarkClaimed(workerId, until);

        if (claimed.Count > 0)
            await db.SaveChangesAsync(ct);

        await tx.CommitAsync(ct);
        return claimed;
    }

    private static bool IsInMemory(DbContext context) =>
        context.Database.ProviderName?.Contains("InMemory", StringComparison.OrdinalIgnoreCase)
        == true;
}
