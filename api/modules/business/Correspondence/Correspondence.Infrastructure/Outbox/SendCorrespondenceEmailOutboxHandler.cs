using System.Text.Json;
using Correspondence.Application;
using Correspondence.Application.Threads.Commands;
using Correspondence.Domain.Enums;
using Correspondence.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Setup.Application.Outbox;

namespace Correspondence.Infrastructure.Outbox;

/// <summary>
/// Entrega asíncrona de correos salientes vía el outbox genérico (setup.outbox_messages).
/// No marca el <c>EmailMessage</c> como Failed ante una excepción transitoria: la deja lanzar
/// para que el outbox genérico reintente según su propia política; el mensaje permanece en
/// Queued mientras tanto, lo que además mantiene <see cref="HandleAsync"/> idempotente.
///
/// <para>
/// El refresco de "Enviando…" → Sent/Failed en el admin no se avisa a mano: <c>EmailMessage</c>
/// es <c>IBroadcastable</c>, así que el <c>SaveChangesAsync</c> único del lote que hace
/// <c>OutboxBatchProcessor</c> tras invocar a todos los handlers ya dispara el "invalidate" del
/// interceptor de Realtime — y, a diferencia de un aviso manual desde acá, sale recién después
/// de ese commit, no antes.
/// </para>
/// </summary>
internal sealed class SendCorrespondenceEmailOutboxHandler(
    IMailboxAccountRepository mailboxes,
    IEmailMessageRepository messages,
    IMailProviderConnectorFactory connectorFactory,
    IMailboxCredentialProtector protector,
    ILogger<SendCorrespondenceEmailOutboxHandler> logger
) : IOutboxMessageHandler
{
    public string MessageType => "Correspondence.EmailQueued";

    public async Task HandleAsync(string payloadJson, CancellationToken ct)
    {
        var data = JsonSerializer.Deserialize<CorrespondenceEmailQueuedEvent>(payloadJson);
        if (data is null)
            return;

        var message = await messages.GetByIdAsync(data.MessageId, ct);
        if (message is null || message.Status != EmailMessageStatus.Queued)
            return;

        var mailbox = await mailboxes
            .Query()
            .FirstOrDefaultAsync(x => x.Id == message.MailboxAccountId, ct);
        if (mailbox is null || mailbox.Status != MailboxStatus.Active)
        {
            message.MarkFailed("El buzón de correo ya no está disponible.");
            logger.LogWarning(
                "No se pudo entregar el correo {MessageId}: el buzón {MailboxId} no está activo.",
                message.Id,
                message.MailboxAccountId
            );
            return;
        }

        try
        {
            var appPassword = protector.Unprotect(mailbox.EncryptedAppPassword);
            var connector = connectorFactory.Resolve(mailbox.Provider);
            var references = message.References?.Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
            );
            var providerMessageId = await connector.SendAsync(
                mailbox.EmailAddress,
                appPassword,
                message.ToAddress,
                message.Subject,
                message.BodyText,
                message.BodyHtml,
                message.InReplyTo,
                references,
                ct
            );
            message.MarkSent(providerMessageId, DateTimeOffset.UtcNow);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(
                ex,
                "No se pudo entregar el correo {MessageId} del buzón {MailboxId}.",
                message.Id,
                mailbox.Id
            );
            throw;
        }
    }
}
