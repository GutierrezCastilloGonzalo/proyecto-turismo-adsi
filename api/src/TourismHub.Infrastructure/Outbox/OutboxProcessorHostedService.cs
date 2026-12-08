using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace TourismHub.Infrastructure.Outbox;

public sealed class OutboxProcessorHostedService(
    IServiceScopeFactory scopeFactory,
    IOptions<OutboxOptions> options,
    ILogger<OutboxProcessorHostedService> logger
) : BackgroundService
{
    private readonly string _workerId = BuildWorkerId();

    private static string BuildWorkerId()
    {
        var raw = $"{Environment.MachineName}:{Environment.ProcessId}:{Guid.NewGuid():N}";
        return raw.Length <= 128 ? raw : raw[..128];
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            logger.LogInformation("El worker de outbox está deshabilitado.");
            return;
        }

        var pollInterval = TimeSpan.FromSeconds(options.Value.PollIntervalSeconds);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var processor = scope.ServiceProvider.GetRequiredService<OutboxBatchProcessor>();
                await processor.ProcessBatchAsync(_workerId, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Error procesando outbox");
            }

            await Task.Delay(pollInterval, stoppingToken);
        }
    }
}
