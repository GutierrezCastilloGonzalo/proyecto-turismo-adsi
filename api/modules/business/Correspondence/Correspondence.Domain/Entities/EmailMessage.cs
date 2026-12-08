using Correspondence.Domain.Enums;
using Realtime.Abstractions;
using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Correspondence.Domain.Entities;

/// <summary>
/// Mensaje individual dentro de un <see cref="EmailThread"/>. Los salientes nacen en Queued
/// y los entrega el outbox genérico (setup.outbox_messages); los entrantes llegan ya
/// materializados por el poller IMAP.
/// </summary>
public sealed class EmailMessage : BaseEntity, IBroadcastable
{
    /// <summary>
    /// Necesario además de <see cref="EmailThread"/>: el outbox handler solo toca esta entidad
    /// (Queued→Sent/Failed), sin modificar el hilo — sin esto, el "Enviando…" nunca se refresca.
    /// </summary>
    public IReadOnlyCollection<string> GetBroadcastPaths() => ["/api/correspondence/threads"];

    public Guid ThreadId { get; private set; }
    public Guid MailboxAccountId { get; private set; }
    public EmailDirection Direction { get; private set; }
    public string? ProviderMessageId { get; private set; }
    public string? InReplyTo { get; private set; }
    public string? References { get; private set; }
    public string FromAddress { get; private set; } = null!;
    public string ToAddress { get; private set; } = null!;
    public string Subject { get; private set; } = null!;
    public string BodyText { get; private set; } = null!;
    public string? BodyHtml { get; private set; }
    public DateTimeOffset? SentAt { get; private set; }
    public EmailMessageStatus Status { get; private set; }
    public string? ErrorMessage { get; private set; }

    private EmailMessage() { }

    private EmailMessage(
        Guid threadId,
        Guid mailboxAccountId,
        EmailDirection direction,
        string? providerMessageId,
        string? inReplyTo,
        IReadOnlyList<string>? references,
        string fromAddress,
        string toAddress,
        string subject,
        string bodyText,
        string? bodyHtml,
        EmailMessageStatus status,
        DateTimeOffset? sentAt
    )
    {
        DomainException.ThrowIf(threadId == Guid.Empty, "El hilo es obligatorio.");
        DomainException.ThrowIf(mailboxAccountId == Guid.Empty, "El buzón es obligatorio.");
        ThreadId = threadId;
        MailboxAccountId = mailboxAccountId;
        Direction = direction;
        ProviderMessageId = NormalizeOptional(providerMessageId, 500);
        InReplyTo = NormalizeOptional(inReplyTo, 500);
        References = NormalizeReferences(references, 2_000);
        FromAddress = Require(fromAddress, 320, nameof(fromAddress)).ToLowerInvariant();
        ToAddress = Require(toAddress, 320, nameof(toAddress)).ToLowerInvariant();
        Subject = Require(subject, 300, nameof(subject));
        BodyText = RequireTruncated(bodyText, 20_000, nameof(bodyText));
        BodyHtml = NormalizeOptional(bodyHtml, 50_000);
        Status = status;
        SentAt = sentAt;
        CreatedAt = DateTimeOffset.UtcNow;
        IsActive = true;
    }

    public static EmailMessage CreateOutbound(
        Guid threadId,
        Guid mailboxAccountId,
        string fromAddress,
        string toAddress,
        string subject,
        string bodyText,
        string? bodyHtml,
        string? inReplyTo,
        IReadOnlyList<string>? references = null
    ) =>
        new(
            threadId,
            mailboxAccountId,
            EmailDirection.Outbound,
            providerMessageId: null,
            inReplyTo,
            references,
            fromAddress,
            toAddress,
            subject,
            bodyText,
            bodyHtml,
            EmailMessageStatus.Queued,
            sentAt: null
        );

    public static EmailMessage CreateInbound(
        Guid threadId,
        Guid mailboxAccountId,
        string providerMessageId,
        string? inReplyTo,
        IReadOnlyList<string>? references,
        string fromAddress,
        string toAddress,
        string subject,
        string bodyText,
        string? bodyHtml,
        DateTimeOffset receivedAt
    ) =>
        new(
            threadId,
            mailboxAccountId,
            EmailDirection.Inbound,
            providerMessageId,
            inReplyTo,
            references,
            fromAddress,
            toAddress,
            subject,
            bodyText,
            bodyHtml,
            EmailMessageStatus.Received,
            sentAt: receivedAt
        );

    /// <summary>
    /// Arma los headers de respuesta (In-Reply-To/References) a partir del último mensaje del
    /// hilo, tanto para persistir en el propio <see cref="EmailMessage"/> saliente como para
    /// mandarlos por SMTP — así el threading también funciona del lado de Gmail/el receptor,
    /// no solo en nuestra BD.
    /// </summary>
    public static (string? InReplyTo, IReadOnlyList<string> References) BuildReplyHeaders(
        EmailMessage? parent
    )
    {
        if (parent?.ProviderMessageId is not { } parentId)
            return (null, []);

        var chain = ParseReferences(parent.References).ToList();
        if (!chain.Contains(parentId))
            chain.Add(parentId);
        return (parentId, chain);
    }

    private static IEnumerable<string> ParseReferences(string? raw) =>
        string.IsNullOrWhiteSpace(raw)
            ? []
            : raw.Split(
                ' ',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
            );

    public void MarkSent(string providerMessageId, DateTimeOffset sentAt)
    {
        DomainException.ThrowIf(
            Status != EmailMessageStatus.Queued,
            $"No se puede marcar enviado un mensaje en estado {Status}."
        );
        ProviderMessageId = NormalizeOptional(providerMessageId, 500);
        Status = EmailMessageStatus.Sent;
        SentAt = sentAt;
        ErrorMessage = null;
        TouchUpdatedAt(sentAt);
    }

    public void MarkFailed(string error)
    {
        Status = EmailMessageStatus.Failed;
        ErrorMessage = Require(error, 1_000, nameof(error));
        TouchUpdatedAt();
    }

    private static string Require(string value, int maxLength, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameterName);
        var normalized = value.Trim();
        DomainException.ThrowIf(
            normalized.Length > maxLength,
            $"{parameterName} no puede superar {maxLength} caracteres."
        );
        return normalized;
    }

    /// <summary>
    /// Como <see cref="Require"/> pero recorta en vez de rechazar: un cuerpo de correo largo
    /// (una cadena de respuestas, una firma con imágenes en base64 embebida como texto) no es un
    /// estado de dominio inválido — es contenido real que igual queremos guardar. Rechazarlo
    /// hacía que <c>GmailInboxSyncService</c> nunca pudiera importar ese mensaje: el mismo correo
    /// volvía a aparecer en cada IDLE y el buzón entero quedaba en un ciclo de reintento sin fin.
    /// </summary>
    private static string RequireTruncated(string value, int maxLength, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameterName);
        var normalized = value.Trim();
        return normalized.Length > maxLength ? normalized[..maxLength] : normalized;
    }

    private static string? NormalizeOptional(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var trimmed = value.Trim();
        return trimmed.Length > maxLength ? trimmed[..maxLength] : trimmed;
    }

    /// <summary>
    /// A diferencia de <see cref="NormalizeOptional"/>, recorta por token completo (nunca a la
    /// mitad de un Message-ID) y se queda con los más RECIENTES si no entran todos — son los
    /// que más importan para el matching de hilos de un próximo mensaje.
    /// </summary>
    private static string? NormalizeReferences(IReadOnlyList<string>? references, int maxLength)
    {
        if (references is null || references.Count == 0)
            return null;

        var kept = new List<string>();
        var length = 0;
        for (var i = references.Count - 1; i >= 0; i--)
        {
            var id = references[i]?.Trim();
            if (string.IsNullOrEmpty(id))
                continue;

            var addedLength = id.Length + (kept.Count > 0 ? 1 : 0);
            if (length + addedLength > maxLength)
                break;

            kept.Add(id);
            length += addedLength;
        }

        kept.Reverse();
        return kept.Count == 0 ? null : string.Join(' ', kept);
    }
}
