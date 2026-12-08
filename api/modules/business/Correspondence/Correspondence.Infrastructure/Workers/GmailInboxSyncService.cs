using Correspondence.Application;
using Correspondence.Domain.Entities;
using Correspondence.Domain.Enums;
using Correspondence.Domain.Repositories;
using MailKit.Security;
using Messaging.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Setup.Application.Common;
using Setup.Domain.Exceptions;
using Setup.Domain.ValueObjects;
using Storage.Abstractions;

namespace Correspondence.Infrastructure.Workers;

/// <summary>
/// Sincroniza un buzón (scoped, una llamada corta por invocación — ver
/// <see cref="GmailIdleWatcherService"/>, que la dispara al conectar y cada vez que el IDLE
/// avisa). Idempotente: cada mensaje entrante se identifica por su Message-ID dentro del
/// buzón, así que reintentar nunca duplica filas.
/// </summary>
internal sealed class GmailInboxSyncService(
    IMailboxAccountRepository mailboxes,
    IEmailThreadRepository threads,
    IEmailMessageRepository messages,
    ICustomerDirectory customerDirectory,
    IMailProviderConnectorFactory connectorFactory,
    IMailboxCredentialProtector protector,
    IStorageService storage,
    INotifier notifier,
    IUnitOfWork uow,
    ILogger<GmailInboxSyncService> logger
)
{
    /// <summary>
    /// No hay un módulo Notifications propio para Correspondence todavía (categorías viven
    /// hoy solo en Notifications.Domain, de otro dominio) — se define acá en vez de forzar
    /// una referencia nueva desde Correspondence.Domain por una sola categoría.
    /// </summary>
    private static readonly NotificationCategory Category = new(
        "Correspondence",
        new WordForms("Correo") { Plural = "Correos" }
    );

    public async Task SyncMailboxAsync(Guid mailboxId, CancellationToken ct)
    {
        var mailbox = await mailboxes.Query().FirstOrDefaultAsync(x => x.Id == mailboxId, ct);
        if (mailbox is null || mailbox.Status != MailboxStatus.Active)
            return;

        var appPassword = protector.Unprotect(mailbox.EncryptedAppPassword);
        var connector = connectorFactory.Resolve(mailbox.Provider);

        FetchedMailBatch batch;
        try
        {
            batch = await connector.FetchNewMessagesAsync(
                mailbox.EmailAddress,
                appPassword,
                mailbox.LastSyncUid,
                ct
            );
        }
        catch (AuthenticationException)
        {
            mailbox.MarkInvalid(
                "La contraseña de aplicación ya no es válida. Reconéctala desde tu perfil."
            );
            await uow.SaveChangesAsync(ct);
            await NotifyReconnectRequiredAsync(mailbox.AccountId, ct);
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var touchedThreads = new Dictionary<Guid, string>();
        // Igual que antes pero para threading real: SaveChanges se hace una sola vez al final,
        // así que un mensaje del lote que responde a OTRO mensaje del mismo lote todavía no
        // encontraría a su padre en la BD — este mapa (Message-ID del padre → hilo) cubre ese
        // caso sin tener que guardar entre mensajes. threadCache evita releer el mismo hilo
        // dos veces dentro del lote.
        var resolvedThreadId = new Dictionary<string, Guid>();
        var threadCache = new Dictionary<Guid, EmailThread>();
        foreach (var fetched in batch.Messages)
        {
            if (
                await messages.ExistsByProviderMessageIdAsync(
                    mailbox.Id,
                    fetched.ProviderMessageId,
                    ct
                )
            )
                continue;

            var participant = fetched.FromAddress.Trim().ToLowerInvariant();
            var candidateIds = BuildCandidateIds(fetched.InReplyTo, fetched.References);

            Guid? threadId = null;
            foreach (var id in candidateIds)
            {
                if (resolvedThreadId.TryGetValue(id, out var cachedId))
                {
                    threadId = cachedId;
                    break;
                }
            }
            threadId ??=
                candidateIds.Count == 0
                    ? null
                    : await messages.FindThreadIdByAnyProviderMessageIdAsync(
                        mailbox.Id,
                        candidateIds,
                        ct
                    );

            var isNewThread = threadId is null;
            EmailThread thread;
            if (threadId is { } foundId)
            {
                if (!threadCache.TryGetValue(foundId, out thread!))
                {
                    thread =
                        await threads.GetByIdAsync(foundId, ct)
                        ?? throw new InvalidOperationException(
                            $"El hilo {foundId} referenciado por un mensaje ya no existe."
                        );
                    threadCache[foundId] = thread;
                }
            }
            else
            {
                var customerId = await customerDirectory.FindCustomerIdByEmailAsync(
                    participant,
                    ct
                );
                thread = EmailThread.Start(
                    mailbox.Id,
                    participant,
                    fetched.Subject,
                    customerId,
                    fetched.Category
                );
                threads.Add(thread);
                threadCache[thread.Id] = thread;
            }

            // Un mensaje inválido (ej. un dato fuera de rango que el dominio rechaza) no debe
            // tumbar el lote entero: sin este aislamiento, ese único correo hacía fallar todo
            // SyncMailboxAsync antes de llegar a RecordSync/SaveChanges, así que el mismo lote
            // se releía en cada IDLE y el buzón quedaba en un ciclo de reintento sin fin.
            try
            {
                var message = EmailMessage.CreateInbound(
                    thread.Id,
                    mailbox.Id,
                    fetched.ProviderMessageId,
                    fetched.InReplyTo,
                    fetched.References,
                    fetched.FromAddress,
                    fetched.ToAddress,
                    fetched.Subject,
                    fetched.BodyText,
                    fetched.BodyHtml,
                    fetched.ReceivedAt
                );
                messages.Add(message);
                thread.RegisterInbound(fetched.Subject, fetched.ReceivedAt);

                foreach (var attachment in fetched.Attachments)
                    uow.Add(await UploadAttachmentAsync(mailbox.Id, message.Id, attachment, ct));

                resolvedThreadId[fetched.ProviderMessageId] = thread.Id;
                touchedThreads[thread.Id] = participant;
            }
            catch (DomainException ex)
            {
                logger.LogWarning(
                    ex,
                    "Mensaje {ProviderMessageId} del buzón {MailboxId} rechazado por el dominio, se omite.",
                    fetched.ProviderMessageId,
                    mailbox.Id
                );
                if (isNewThread)
                {
                    threads.Remove(thread);
                    threadCache.Remove(thread.Id);
                }
            }
        }

        mailbox.RecordSync(batch.HighestUid, now);
        await uow.SaveChangesAsync(ct);

        // Recién acá, con todo ya persistido: si un mensaje del lote fallara antes de este
        // punto, no queremos haber avisado al frontend de algo que nunca se guardó.
        foreach (var (threadId, participant) in touchedThreads)
            await NotifyNewMessageAsync(mailbox.AccountId, threadId, participant, ct);
    }

    /// <summary>
    /// Ancestros candidatos para resolver a qué hilo pertenece un mensaje: el padre inmediato
    /// (In-Reply-To) más toda la cadena (References) — si el padre inmediato no está en
    /// nuestra BD (ej. nunca lo sincronizamos) pero sí un abuelo, igual encuentra el hilo.
    /// </summary>
    private static List<string> BuildCandidateIds(
        string? inReplyTo,
        IReadOnlyList<string> references
    )
    {
        var ids = new List<string>();
        if (!string.IsNullOrWhiteSpace(inReplyTo))
            ids.Add(inReplyTo.Trim());
        foreach (var reference in references)
        {
            if (!string.IsNullOrWhiteSpace(reference) && !ids.Contains(reference))
                ids.Add(reference.Trim());
        }
        return ids;
    }

    private async Task<EmailAttachment> UploadAttachmentAsync(
        Guid mailboxId,
        Guid messageId,
        FetchedMailAttachment attachment,
        CancellationToken ct
    )
    {
        string? url = null;
        try
        {
            var uploaded = await storage.UploadFileAsync(
                new StorageFileDto(
                    attachment.Content,
                    attachment.FileName,
                    ContentType: attachment.ContentType
                ),
                new StorageUploadOptions(Path: $"correspondence/{mailboxId}"),
                ct
            );
            url = uploaded.Url;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo subir el adjunto {FileName}.", attachment.FileName);
        }

        return EmailAttachment.Create(
            messageId,
            attachment.FileName,
            attachment.ContentType,
            attachment.Content.LongLength,
            url
        );
    }

    /// <summary>
    /// Notificación real (guardada en la campanita, sin toast en vivo — a propósito) de que el
    /// buzón necesita reconectarse. El refresco de <c>/api/correspondence/mailbox</c> en el
    /// admin ya no se manda a mano por acá: <c>mailbox.MarkInvalid(...)</c> (llamado antes de
    /// este método, ver <see cref="SyncMailboxAsync"/>) lo dispara solo, porque
    /// <see cref="Domain.Entities.MailboxAccount"/> implementa <c>IBroadcastable</c> — el
    /// interceptor de Realtime ya avisa "invalidate" tras el <c>SaveChangesAsync</c> que guardó
    /// ese cambio de estado.
    /// </summary>
    private async Task NotifyReconnectRequiredAsync(Guid accountId, CancellationToken ct)
    {
        var audience = new Audience.SpecificUser(accountId);
        var content = new ComposedContent
        {
            Title = "Tu buzón de correo necesita reconectarse",
            Description = "La contraseña de aplicación ya no es válida.",
            ActionLabel = "Reconectar",
            ActionUrl = "/account/mail-server",
        };

        // Solo Persistent (campanita): el toast en vivo se quitó a pedido — la campanita ya
        // es suficiente y evita el doble aviso (toast + campanita) para lo mismo.
        await notifier.DispatchAsync(
            new NotificationSpec
            {
                Persistent =
                [
                    new PersistentRecipient
                    {
                        Audience = audience,
                        Severity = Severity.Warning,
                        Content = content,
                        Category = Category,
                        Priority = NotificationPriority.High,
                    },
                ],
            },
            ct
        );
    }

    /// <summary>
    /// Ver <see cref="NotifyReconnectRequiredAsync"/> — misma separación de responsabilidades:
    /// el refresco de <c>/api/correspondence/threads</c> en el admin lo dispara solo
    /// <see cref="Domain.Entities.EmailThread"/>/<see cref="Domain.Entities.EmailMessage"/> por
    /// ser <c>IBroadcastable</c> (ya se agregaron/modificaron antes de este método, ver
    /// <see cref="SyncMailboxAsync"/>), no hace falta mandar nada a mano acá.
    /// </summary>
    private async Task NotifyNewMessageAsync(
        Guid accountId,
        Guid threadId,
        string participantEmail,
        CancellationToken ct
    )
    {
        var audience = new Audience.SpecificUser(accountId);
        var content = new ComposedContent
        {
            Title = "Nuevo mensaje en tu buzón de correo",
            Description = participantEmail,
            ActionLabel = "Ver conversación",
            ActionUrl = $"/correspondence?thread={threadId}",
        };

        // Solo Persistent (campanita), sin toast en vivo — mismo criterio que
        // NotifyReconnectRequiredAsync.
        await notifier.DispatchAsync(
            new NotificationSpec
            {
                Persistent =
                [
                    new PersistentRecipient
                    {
                        Audience = audience,
                        Severity = Severity.Info,
                        Content = content,
                        Category = Category,
                    },
                ],
            },
            ct
        );
    }
}
