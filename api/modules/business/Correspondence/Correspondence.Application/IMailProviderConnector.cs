using Correspondence.Domain.Enums;

namespace Correspondence.Application;

/// <summary>
/// Puerto único de conectividad de correo (IMAP+SMTP) por proveedor. La única implementación
/// hoy es Gmail (auth básica con contraseña de aplicación). Agregar Outlook/M365 más adelante
/// es una nueva implementación de esta interfaz (OAuth2/XOAUTH2) — no requiere tocar el resto
/// del módulo. Ver docs/correspondence.md.
/// </summary>
public interface IMailProviderConnector
{
    /// <summary>Intenta autenticar contra IMAP. Lanza si las credenciales son inválidas.</summary>
    Task TestConnectionAsync(
        string emailAddress,
        string appPassword,
        CancellationToken ct = default
    );

    /// <summary>Envía por SMTP con las credenciales del propio buzón. Devuelve el Message-ID.</summary>
    Task<string> SendAsync(
        string emailAddress,
        string appPassword,
        string toAddress,
        string subject,
        string bodyText,
        string? bodyHtml,
        string? inReplyTo,
        IReadOnlyList<string>? references,
        CancellationToken ct = default
    );

    /// <summary>
    /// Trae mensajes nuevos desde <paramref name="sinceUid"/> (exclusivo). <c>null</c> trae
    /// solo los más recientes para inicializar el cursor sin importar todo el historial.
    /// </summary>
    Task<FetchedMailBatch> FetchNewMessagesAsync(
        string emailAddress,
        string appPassword,
        uint? sinceUid,
        CancellationToken ct = default
    );
}

public sealed record FetchedMailBatch(uint? HighestUid, IReadOnlyList<FetchedMailMessage> Messages);

public sealed record FetchedMailMessage(
    uint Uid,
    string ProviderMessageId,
    string? InReplyTo,
    IReadOnlyList<string> References,
    string FromAddress,
    string ToAddress,
    string Subject,
    string BodyText,
    string? BodyHtml,
    DateTimeOffset ReceivedAt,
    IReadOnlyList<FetchedMailAttachment> Attachments,
    EmailCategory Category
);

public sealed record FetchedMailAttachment(string FileName, string ContentType, byte[] Content);
