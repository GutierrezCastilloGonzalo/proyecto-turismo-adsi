using Correspondence.Domain.Enums;
using Realtime.Abstractions;
using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Correspondence.Domain.Entities;

/// <summary>
/// Conversación agrupada por contraparte (o por Message-ID/References cuando aplica) dentro
/// de un buzón. Es la unidad que el frontend muestra como "chat".
/// </summary>
public sealed class EmailThread : BaseEntity, IBroadcastable
{
    /// <summary>
    /// Ruta base: por el matching de prefijo del interceptor, invalida tanto el listado
    /// (/api/correspondence/threads) como cualquier conversación abierta
    /// (/api/correspondence/threads/{id}/messages) sin necesitar el id resuelto — la query key
    /// de ese segundo endpoint en el admin guarda la plantilla sin interpolar.
    /// </summary>
    public IReadOnlyCollection<string> GetBroadcastPaths() => ["/api/correspondence/threads"];

    public Guid MailboxAccountId { get; private set; }
    public Guid? CustomerId { get; private set; }
    public string ParticipantEmail { get; private set; } = null!;
    public string? Subject { get; private set; }
    public DateTimeOffset LastMessageAt { get; private set; }
    public int UnreadCount { get; private set; }
    public bool IsArchived { get; private set; }

    /// <summary>
    /// Categoría de Gmail del PRIMER mensaje del hilo — se fija una sola vez acá, nunca se
    /// reclasifica con mensajes posteriores (Gmail tampoco re-archiva una conversación ya
    /// categorizada).
    /// </summary>
    public EmailCategory Category { get; private set; }

    private EmailThread() { }

    private EmailThread(
        Guid mailboxAccountId,
        string participantEmail,
        string? subject,
        Guid? customerId,
        EmailCategory category
    )
    {
        DomainException.ThrowIf(mailboxAccountId == Guid.Empty, "El buzón es obligatorio.");
        MailboxAccountId = mailboxAccountId;
        ParticipantEmail = Require(participantEmail, 320, nameof(participantEmail))
            .ToLowerInvariant();
        Subject = NormalizeOptional(subject, 300);
        CustomerId = customerId;
        Category = category;
        LastMessageAt = DateTimeOffset.UtcNow;
        CreatedAt = DateTimeOffset.UtcNow;
        IsActive = true;
    }

    public static EmailThread Start(
        Guid mailboxAccountId,
        string participantEmail,
        string? subject,
        Guid? customerId,
        EmailCategory category = EmailCategory.Primary
    ) => new(mailboxAccountId, participantEmail, subject, customerId, category);

    public void RegisterInbound(string? subject, DateTimeOffset at)
    {
        Subject ??= NormalizeOptional(subject, 300);
        LastMessageAt = at;
        UnreadCount++;
        IsArchived = false;
        TouchUpdatedAt(at);
    }

    public void RegisterOutbound(DateTimeOffset at)
    {
        LastMessageAt = at;
        TouchUpdatedAt(at);
    }

    public void MarkRead()
    {
        UnreadCount = 0;
        TouchUpdatedAt();
    }

    public void AssignCustomer(Guid customerId)
    {
        CustomerId = customerId;
        TouchUpdatedAt();
    }

    public void SetArchived(bool archived)
    {
        IsArchived = archived;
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

    private static string? NormalizeOptional(string? value, int maxLength) =>
        string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim()[..Math.Min(value.Trim().Length, maxLength)];
}
