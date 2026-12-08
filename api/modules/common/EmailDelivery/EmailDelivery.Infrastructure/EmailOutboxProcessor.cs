using System.Net.Sockets;
using System.Security.Authentication;
using Email.Abstractions;
using EmailDelivery.Domain.Entities;
using EmailDelivery.Domain.Enums;
using MailKit.Net.Smtp;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EmailDelivery.Infrastructure;

/// <summary>
/// Reclama filas en una transacción corta y entrega fuera de ella. Cada envío usa su propio scope,
/// por lo que nunca comparte un DbContext entre operaciones paralelas.
/// </summary>
internal sealed class EmailOutboxProcessor(
    IServiceScopeFactory scopeFactory,
    IOptions<EmailDeliveryOptions> options,
    ILogger<EmailOutboxProcessor> logger
)
{
    public async Task ProcessPendingDeliveriesAsync(string workerId, CancellationToken ct)
    {
        var deliveries = await ClaimBatchAsync(workerId, ct);
        if (deliveries.Count == 0)
            return;

        await Parallel.ForEachAsync(
            deliveries,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = options.Value.MaxParallelSends,
                CancellationToken = ct,
            },
            DeliverAsync
        );
    }

    public async Task<EmailOutboxBacklogSnapshot?> GetOldestPendingDeliveryAsync(
        CancellationToken ct
    )
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<DbContext>();
        return await context
            .Set<EmailOutboxMessage>()
            .AsNoTracking()
            .Where(x =>
                x.Status == EmailDeliveryStatus.Pending
                || x.Status == EmailDeliveryStatus.RetryScheduled
            )
            .OrderBy(x => x.CreatedAt)
            .Select(x => new EmailOutboxBacklogSnapshot(
                x.Id,
                x.Status,
                x.AttemptCount,
                x.CreatedAt
            ))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<int> PurgeExpiredDeliveriesAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<DbContext>();
        var now = DateTimeOffset.UtcNow;
        var settings = options.Value;
        var sentBefore = now.AddDays(-settings.SentRetentionDays);
        var skippedBefore = now.AddDays(-settings.SkippedRetentionDays);
        var failedBefore = now.AddDays(-settings.FailedRetentionDays);

        var ids = await context
            .Set<EmailOutboxMessage>()
            .AsNoTracking()
            .Where(x =>
                (x.Status == EmailDeliveryStatus.Sent && x.SentAt < sentBefore)
                || (x.Status == EmailDeliveryStatus.Skipped && x.CreatedAt < skippedBefore)
                || (x.Status == EmailDeliveryStatus.Failed && x.UpdatedAt < failedBefore)
            )
            .OrderBy(x => x.CreatedAt)
            .Select(x => x.Id)
            .Take(settings.CleanupBatchSize)
            .ToListAsync(ct);

        if (ids.Count == 0)
            return 0;

        var deleted = await context
            .Set<EmailOutboxMessage>()
            .Where(x => ids.Contains(x.Id))
            .ExecuteDeleteAsync(ct);
        logger.LogInformation("Se purgaron {DeletedCount} entregas de correo terminales.", deleted);
        return deleted;
    }

    private async Task<List<LeasedEmailDelivery>> ClaimBatchAsync(
        string workerId,
        CancellationToken ct
    )
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<DbContext>();
        var now = DateTimeOffset.UtcNow;
        var settings = options.Value;
        var legacyExpiredAt = now.AddSeconds(-settings.LeaseSeconds);
        List<EmailOutboxMessage> batch;

        if (
            context.Database.ProviderName?.Contains("InMemory", StringComparison.OrdinalIgnoreCase)
            == true
        )
        {
            batch = await context
                .Set<EmailOutboxMessage>()
                .Where(x =>
                    (
                        x.Status == EmailDeliveryStatus.Pending
                        || x.Status == EmailDeliveryStatus.RetryScheduled
                    )
                        && x.NextAttemptAt <= now
                    || x.Status == EmailDeliveryStatus.Sending
                        && (
                            (x.LockedUntil != null && x.LockedUntil < now)
                            || (
                                x.LockedUntil == null
                                && x.LastAttemptAt != null
                                && x.LastAttemptAt < legacyExpiredAt
                            )
                        )
                )
                .OrderBy(x => x.NextAttemptAt)
                .ThenBy(x => x.CreatedAt)
                .Take(settings.BatchSize)
                .ToListAsync(ct);
        }
        else
        {
            await using var transaction = await context.Database.BeginTransactionAsync(ct);
            batch = await context
                .Set<EmailOutboxMessage>()
                .FromSqlInterpolated(
                    $"""
                    SELECT *
                    FROM email_delivery.email_outbox_messages
                    WHERE "IsActive" = TRUE
                      AND (
                        ("Status" IN ('Pending', 'RetryScheduled') AND "NextAttemptAt" <= {now})
                        OR (
                          "Status" = 'Sending'
                          AND (
                            ("LockedUntil" IS NOT NULL AND "LockedUntil" < {now})
                            OR ("LockedUntil" IS NULL AND "LastAttemptAt" IS NOT NULL AND "LastAttemptAt" < {legacyExpiredAt})
                          )
                        )
                      )
                    ORDER BY "NextAttemptAt", "CreatedAt"
                    LIMIT {settings.BatchSize}
                    FOR UPDATE SKIP LOCKED
                    """
                )
                .IgnoreQueryFilters()
                .ToListAsync(ct);

            var claimed = ClaimOrRecover(batch, workerId, now, settings);
            if (batch.Count > 0)
                await context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return claimed;
        }

        var inMemoryClaimed = ClaimOrRecover(batch, workerId, now, settings);
        if (batch.Count > 0)
            await context.SaveChangesAsync(ct);
        return inMemoryClaimed;
    }

    private static List<LeasedEmailDelivery> ClaimOrRecover(
        IEnumerable<EmailOutboxMessage> batch,
        string workerId,
        DateTimeOffset now,
        EmailDeliveryOptions settings
    )
    {
        var claimed = new List<LeasedEmailDelivery>();
        foreach (var message in batch)
        {
            if (message.Status == EmailDeliveryStatus.Sending)
            {
                message.RecoverExpiredLease(now, now.AddSeconds(1));
                continue;
            }

            var leaseId = Guid.NewGuid();
            message.Claim(leaseId, workerId, now, now.AddSeconds(settings.LeaseSeconds));
            claimed.Add(
                new LeasedEmailDelivery(
                    message.Id,
                    leaseId,
                    workerId,
                    message.Recipient!,
                    message.Subject,
                    message.HtmlBody,
                    message.PlainTextBody,
                    message.CreatedAt,
                    message.AttemptCount,
                    message.MaxAttempts
                )
            );
        }

        return claimed;
    }

    private async ValueTask DeliverAsync(LeasedEmailDelivery delivery, CancellationToken hostCt)
    {
        var startedAt = DateTimeOffset.UtcNow;
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var sender = scope.ServiceProvider.GetRequiredService<IEmailSender>();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(hostCt);
            timeout.CancelAfter(TimeSpan.FromSeconds(options.Value.SmtpTimeoutSeconds));
            await sender.SendAsync(
                new EmailMessage(
                    delivery.Recipient,
                    delivery.Subject,
                    delivery.HtmlBody,
                    PlainTextBody: delivery.PlainTextBody
                ),
                timeout.Token
            );

            var sentAt = DateTimeOffset.UtcNow;
            if (await CompleteSuccessAsync(delivery, sentAt, hostCt))
                logger.LogInformation(
                    "Correo de outbox {EmailDeliveryId} enviado. Estado Sent. Intento {AttemptCount}/{MaxAttempts}. DuracionSmtpMs {SmtpDurationMs}. EdadMensajeMs {MessageAgeMs}.",
                    delivery.MessageId,
                    delivery.AttemptCount,
                    delivery.MaxAttempts,
                    (sentAt - startedAt).TotalMilliseconds,
                    (sentAt - delivery.CreatedAt).TotalMilliseconds
                );
        }
        catch (OperationCanceledException) when (hostCt.IsCancellationRequested) { }
        catch (Exception exception)
        {
            var failedAt = DateTimeOffset.UtcNow;
            var classification = EmailFailureClassifier.Classify(exception);
            var nextAttemptAt = classification.IsPermanent
                ? failedAt
                : EmailRetryPolicy.NextAttemptAt(delivery.AttemptCount, failedAt, options.Value);
            if (
                await CompleteFailureAsync(
                    delivery,
                    failedAt,
                    nextAttemptAt,
                    classification,
                    hostCt
                )
            )
                logger.LogWarning(
                    "No se pudo enviar el correo de outbox {EmailDeliveryId}. Intento {AttemptCount}/{MaxAttempts}. CodigoError {ErrorCode}. Permanente {Permanent}. SiguienteIntento {NextAttemptAt}. DuracionSmtpMs {SmtpDurationMs}. EdadMensajeMs {MessageAgeMs}.",
                    delivery.MessageId,
                    delivery.AttemptCount,
                    delivery.MaxAttempts,
                    classification.Code,
                    classification.IsPermanent,
                    nextAttemptAt,
                    (failedAt - startedAt).TotalMilliseconds,
                    (failedAt - delivery.CreatedAt).TotalMilliseconds
                );
        }
    }

    private async Task<bool> CompleteSuccessAsync(
        LeasedEmailDelivery delivery,
        DateTimeOffset sentAt,
        CancellationToken ct
    )
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<DbContext>();
        var message = await FindOwnedDeliveryAsync(context, delivery, ct);
        if (message is null)
            return false;

        message.MarkSent(delivery.LeaseId, sentAt);
        await context.SaveChangesAsync(ct);
        return true;
    }

    private async Task<bool> CompleteFailureAsync(
        LeasedEmailDelivery delivery,
        DateTimeOffset failedAt,
        DateTimeOffset nextAttemptAt,
        EmailFailureClassification classification,
        CancellationToken ct
    )
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<DbContext>();
        var message = await FindOwnedDeliveryAsync(context, delivery, ct);
        if (message is null)
            return false;

        message.RegisterFailure(
            delivery.LeaseId,
            failedAt,
            nextAttemptAt,
            classification.Code,
            classification.IsPermanent,
            classification.Code
        );
        await context.SaveChangesAsync(ct);
        return true;
    }

    private async Task<EmailOutboxMessage?> FindOwnedDeliveryAsync(
        DbContext context,
        LeasedEmailDelivery delivery,
        CancellationToken ct
    )
    {
        var message = await context
            .Set<EmailOutboxMessage>()
            .SingleOrDefaultAsync(
                x =>
                    x.Id == delivery.MessageId
                    && x.Status == EmailDeliveryStatus.Sending
                    && x.LeaseId == delivery.LeaseId
                    && x.LockedBy == delivery.WorkerId,
                ct
            );
        if (message is null)
            logger.LogInformation(
                "La entrega de correo {EmailDeliveryId} ya no pertenece al lease actual; se ignora su resultado.",
                delivery.MessageId
            );
        return message;
    }
}

internal sealed record LeasedEmailDelivery(
    Guid MessageId,
    Guid LeaseId,
    string WorkerId,
    string Recipient,
    string Subject,
    string HtmlBody,
    string PlainTextBody,
    DateTimeOffset CreatedAt,
    int AttemptCount,
    int MaxAttempts
);

internal sealed record EmailOutboxBacklogSnapshot(
    Guid MessageId,
    EmailDeliveryStatus Status,
    int AttemptCount,
    DateTimeOffset CreatedAt
);

internal sealed record EmailFailureClassification(string Code, bool IsPermanent);

internal static class EmailFailureClassifier
{
    public static EmailFailureClassification Classify(Exception exception)
    {
        var permanent = exception switch
        {
            AuthenticationException => true,
            FormatException => true,
            ArgumentException => true,
            SmtpCommandException smtp => (int)smtp.StatusCode >= 500,
            SmtpProtocolException => false,
            TimeoutException => false,
            SocketException => false,
            IOException => false,
            OperationCanceledException => false,
            _ => false,
        };
        return new EmailFailureClassification(exception.GetType().Name, permanent);
    }
}
