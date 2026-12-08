using System.Collections.Concurrent;
using Correspondence.Application;
using Correspondence.Domain.Enums;
using Correspondence.Domain.Repositories;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Setup.Application.Common;

namespace Correspondence.Infrastructure.Workers;

/// <summary>
/// Reemplaza al viejo poller: una conexión IMAP persistente por buzón activo, en
/// <c>IDLE</c>, que Gmail despierta apenas llega un correo (o cada
/// <see cref="CorrespondenceOptions.IdleRefreshMinutes"/> por prevención, porque Gmail
/// corta el IDLE a los ~29 min si nadie lo renueva). Arranca/detiene cada conexión por
/// <see cref="MailboxWatchSignal"/>, nunca sondeando la base de datos.
/// </summary>
internal sealed class GmailIdleWatcherService(
    IServiceScopeFactory scopeFactory,
    MailboxWatchSignal signal,
    IOptions<CorrespondenceOptions> options,
    ILogger<GmailIdleWatcherService> logger
) : BackgroundService
{
    private readonly ConcurrentDictionary<Guid, CancellationTokenSource> _watched = new();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            logger.LogInformation("El watcher IMAP IDLE de Correspondence está deshabilitado.");
            return;
        }

        await SeedActiveMailboxesAsync(stoppingToken);

        try
        {
            await foreach (var accountId in signal.Reader.ReadAllAsync(stoppingToken))
                await HandleSignalAsync(accountId, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }

        foreach (var cts in _watched.Values)
            cts.Cancel();
    }

    private async Task SeedActiveMailboxesAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var mailboxes = scope.ServiceProvider.GetRequiredService<IMailboxAccountRepository>();
            var active = await mailboxes.GetActiveMailboxesAsync(ct);
            foreach (var mailbox in active)
                StartWatch(mailbox.Id, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudieron sembrar los buzones activos de Correspondence.");
        }
    }

    private async Task HandleSignalAsync(Guid accountId, CancellationToken ct)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var mailboxes = scope.ServiceProvider.GetRequiredService<IMailboxAccountRepository>();
            var mailbox = await mailboxes.GetByAccountIdAsync(accountId, ct);

            if (mailbox is { Status: MailboxStatus.Active })
                StartWatch(mailbox.Id, ct);
            else if (mailbox is not null)
                StopWatch(mailbox.Id);
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "No se pudo procesar la señal de buzón para la cuenta {AccountId}.",
                accountId
            );
        }
    }

    private void StartWatch(Guid mailboxId, CancellationToken parentCt)
    {
        if (_watched.ContainsKey(mailboxId))
            return;

        var cts = CancellationTokenSource.CreateLinkedTokenSource(parentCt);
        if (!_watched.TryAdd(mailboxId, cts))
        {
            cts.Dispose();
            return;
        }

        logger.LogInformation("Iniciando vigilancia IMAP IDLE del buzón {MailboxId}.", mailboxId);
        _ = RunWatchLoopAsync(mailboxId, cts);
    }

    private void StopWatch(Guid mailboxId)
    {
        if (_watched.TryRemove(mailboxId, out var cts))
        {
            logger.LogInformation(
                "Deteniendo vigilancia IMAP IDLE del buzón {MailboxId}.",
                mailboxId
            );
            cts.Cancel();
            cts.Dispose();
        }
    }

    /// <summary>Corre el loop y se retira del diccionario solo si sigue siendo "su" CTS
    /// (evita que un watch nuevo, arrancado tras un Stop+Start rápido, sea removido por error).</summary>
    private async Task RunWatchLoopAsync(Guid mailboxId, CancellationTokenSource ownCts)
    {
        try
        {
            await WatchMailboxAsync(mailboxId, ownCts.Token);
        }
        finally
        {
            _watched.TryRemove(new KeyValuePair<Guid, CancellationTokenSource>(mailboxId, ownCts));
        }
    }

    private async Task WatchMailboxAsync(Guid mailboxId, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var (emailAddress, appPassword) = await LoadCredentialsAsync(mailboxId, ct);
                if (emailAddress is null)
                    return; // ya no está Active; nada que vigilar

                using var client = new ImapClient
                {
                    Timeout = options.Value.ImapTimeoutSeconds * 1_000,
                };
                await client.ConnectAsync(
                    options.Value.Gmail.ImapHost,
                    options.Value.Gmail.ImapPort,
                    SecureSocketOptions.SslOnConnect,
                    ct
                );
                await client.AuthenticateAsync(emailAddress, appPassword, ct);
                // Inbox es nullable en MailKit solo hasta que la conexión está autenticada.
                await client.Inbox!.OpenAsync(FolderAccess.ReadOnly, ct);

                if (!client.Capabilities.HasFlag(ImapCapabilities.Idle))
                {
                    logger.LogWarning(
                        "El buzón {MailboxId} no soporta IMAP IDLE; no se puede vigilar en tiempo real.",
                        mailboxId
                    );
                    return;
                }

                logger.LogInformation("Buzón {MailboxId} conectado, entrando en IDLE.", mailboxId);
                if (!await SyncOnceAsync(mailboxId, ct))
                    return;

                while (!ct.IsCancellationRequested)
                {
                    using var doneCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    doneCts.CancelAfter(TimeSpan.FromMinutes(options.Value.IdleRefreshMinutes));
                    try
                    {
                        await client.IdleAsync(doneCts.Token, ct);
                    }
                    catch (OperationCanceledException) when (!ct.IsCancellationRequested)
                    {
                        // Solo venció el refresh proactivo del IDLE; seguimos.
                    }

                    if (ct.IsCancellationRequested)
                        break;

                    if (!await SyncOnceAsync(mailboxId, ct))
                        return;
                }

                if (client.IsConnected)
                    await client.DisconnectAsync(true, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return;
            }
            catch (AuthenticationException)
            {
                await MarkInvalidAsync(mailboxId, ct);
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex,
                    "La conexión IDLE del buzón {MailboxId} se cayó; reintentando en {Seconds}s.",
                    mailboxId,
                    options.Value.ReconnectBackoffSeconds
                );
                try
                {
                    await Task.Delay(
                        TimeSpan.FromSeconds(options.Value.ReconnectBackoffSeconds),
                        ct
                    );
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }
    }

    private async Task<(string? EmailAddress, string AppPassword)> LoadCredentialsAsync(
        Guid mailboxId,
        CancellationToken ct
    )
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var mailboxes = scope.ServiceProvider.GetRequiredService<IMailboxAccountRepository>();
        var protector = scope.ServiceProvider.GetRequiredService<IMailboxCredentialProtector>();
        var mailbox = await mailboxes
            .Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == mailboxId, ct);
        if (mailbox is not { Status: MailboxStatus.Active })
            return (null, string.Empty);

        return (mailbox.EmailAddress, protector.Unprotect(mailbox.EncryptedAppPassword));
    }

    /// <summary>Reusa la sincronización ya probada (misma idempotencia por Message-ID).
    /// Devuelve false si el buzón dejó de estar Active — señal para dejar de vigilarlo.</summary>
    private async Task<bool> SyncOnceAsync(Guid mailboxId, CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var syncService = scope.ServiceProvider.GetRequiredService<GmailInboxSyncService>();
        await syncService.SyncMailboxAsync(mailboxId, ct);

        var mailboxes = scope.ServiceProvider.GetRequiredService<IMailboxAccountRepository>();
        var mailbox = await mailboxes
            .Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == mailboxId, ct);
        return mailbox is { Status: MailboxStatus.Active };
    }

    /// <summary>
    /// El refresco de <c>/api/correspondence/mailbox</c> en el admin ya no se manda a mano: al
    /// ser <c>MailboxAccount</c> un <c>IBroadcastable</c>, el <c>SaveChangesAsync</c> de acá ya
    /// dispara el "invalidate" del interceptor de Realtime.
    /// </summary>
    private async Task MarkInvalidAsync(Guid mailboxId, CancellationToken ct)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var mailboxes = scope.ServiceProvider.GetRequiredService<IMailboxAccountRepository>();
            var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var mailbox = await mailboxes.Query().FirstOrDefaultAsync(x => x.Id == mailboxId, ct);
            if (mailbox is null)
                return;

            mailbox.MarkInvalid(
                "La contraseña de aplicación ya no es válida. Reconéctala desde tu perfil."
            );
            await uow.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo marcar como inválido el buzón {MailboxId}.", mailboxId);
        }
    }
}
