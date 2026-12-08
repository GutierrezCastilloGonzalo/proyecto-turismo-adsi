using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EmailDelivery.Infrastructure;

internal sealed class EmailDeliveryWorker(
    EmailOutboxProcessor processor,
    IOptions<EmailDeliveryOptions> options,
    ILogger<EmailDeliveryWorker> logger
) : BackgroundService
{
    private readonly string _workerId = BuildWorkerId();
    private DateTimeOffset _nextBacklogProbeAt = DateTimeOffset.MinValue;
    private DateTimeOffset _nextCleanupAt = DateTimeOffset.MinValue;
    private Guid? _lastWarnedPendingMessageId;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            logger.LogInformation("El worker de entrega de correos está deshabilitado.");
            return;
        }

        await RunOnceAsync(stoppingToken);
        using var timer = new PeriodicTimer(
            TimeSpan.FromSeconds(options.Value.PollIntervalSeconds)
        );
        while (await timer.WaitForNextTickAsync(stoppingToken))
            await RunOnceAsync(stoppingToken);
    }

    private async Task RunOnceAsync(CancellationToken ct)
    {
        try
        {
            await processor.ProcessPendingDeliveriesAsync(_workerId, ct);
            var now = DateTimeOffset.UtcNow;
            if (now >= _nextBacklogProbeAt)
            {
                await WarnAboutOldPendingDeliveryAsync(ct);
                _nextBacklogProbeAt = now.AddSeconds(options.Value.BacklogProbeIntervalSeconds);
            }

            if (now >= _nextCleanupAt)
            {
                await processor.PurgeExpiredDeliveriesAsync(ct);
                _nextCleanupAt = now.AddHours(options.Value.CleanupIntervalHours);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (Exception exception)
        {
            logger.LogError(exception, "El ciclo del worker de entrega de correos falló.");
        }
    }

    private async Task WarnAboutOldPendingDeliveryAsync(CancellationToken ct)
    {
        var oldest = await processor.GetOldestPendingDeliveryAsync(ct);
        if (
            oldest is null
            || DateTimeOffset.UtcNow - oldest.CreatedAt
                < TimeSpan.FromSeconds(options.Value.PendingAgeWarningSeconds)
        )
        {
            _lastWarnedPendingMessageId = null;
            return;
        }

        if (_lastWarnedPendingMessageId == oldest.MessageId)
            return;

        _lastWarnedPendingMessageId = oldest.MessageId;
        logger.LogWarning(
            "Correo pendiente antiguo detectado. OutboxMessageId {EmailDeliveryId}. Estado {Status}. Intento {AttemptCount}. EdadMensajeMs {MessageAgeMs}.",
            oldest.MessageId,
            oldest.Status,
            oldest.AttemptCount,
            (DateTimeOffset.UtcNow - oldest.CreatedAt).TotalMilliseconds
        );
    }

    private static string BuildWorkerId()
    {
        var raw = $"{Environment.MachineName}:{Environment.ProcessId}:{Guid.NewGuid():N}";
        return raw.Length <= 128 ? raw : raw[..128];
    }
}
