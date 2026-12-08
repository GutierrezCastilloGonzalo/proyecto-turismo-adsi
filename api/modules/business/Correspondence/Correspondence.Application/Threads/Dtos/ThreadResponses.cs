namespace Correspondence.Application.Threads.Dtos;

public sealed record ThreadListItemResponse(
    Guid Id,
    string ParticipantEmail,
    string? Subject,
    DateTimeOffset LastMessageAt,
    int UnreadCount,
    bool IsArchived,
    Guid? CustomerId,
    string? LastMessagePreview,
    string? LastMessageDirection,
    string Category
);

public sealed record ThreadMessageResponse(
    Guid Id,
    Guid ThreadId,
    string Direction,
    string FromAddress,
    string ToAddress,
    string Subject,
    string BodyText,
    string? BodyHtml,
    DateTimeOffset? SentAt,
    string Status,
    IReadOnlyList<EmailAttachmentResponse> Attachments
);

/// <summary>
/// Metadata de un adjunto ya recibido (el archivo vive en Storage/R2, acá solo el puntero).
/// Solo lado entrante por ahora — enviar adjuntos es roadmap, ver docs/correspondence.md.
/// </summary>
public sealed record EmailAttachmentResponse(
    Guid Id,
    string FileName,
    string ContentType,
    long SizeBytes,
    string? StorageUrl
);
