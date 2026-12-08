using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Correspondence.Domain.Entities;

/// <summary>
/// Adjunto de un <see cref="EmailMessage"/>. El contenido vive en Storage (R2); aquí solo
/// se guardan los metadatos y la URL resultante.
/// </summary>
public sealed class EmailAttachment : BaseEntity
{
    public Guid MessageId { get; private set; }
    public string FileName { get; private set; } = null!;
    public string ContentType { get; private set; } = null!;
    public long SizeBytes { get; private set; }
    public string? StorageUrl { get; private set; }

    private EmailAttachment() { }

    private EmailAttachment(
        Guid messageId,
        string fileName,
        string contentType,
        long sizeBytes,
        string? storageUrl
    )
    {
        DomainException.ThrowIf(messageId == Guid.Empty, "El mensaje es obligatorio.");
        MessageId = messageId;
        FileName = Require(fileName, 260, nameof(fileName));
        ContentType = Require(contentType, 200, nameof(contentType));
        SizeBytes = sizeBytes;
        StorageUrl = string.IsNullOrWhiteSpace(storageUrl) ? null : storageUrl.Trim();
        CreatedAt = DateTimeOffset.UtcNow;
        IsActive = true;
    }

    public static EmailAttachment Create(
        Guid messageId,
        string fileName,
        string contentType,
        long sizeBytes,
        string? storageUrl
    ) => new(messageId, fileName, contentType, sizeBytes, storageUrl);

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
}
