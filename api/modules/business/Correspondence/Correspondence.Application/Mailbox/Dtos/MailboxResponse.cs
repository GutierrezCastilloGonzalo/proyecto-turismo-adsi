namespace Correspondence.Application.Mailbox.Dtos;

/// <summary>Nunca incluye la contraseña de aplicación, ni cifrada ni en texto plano.</summary>
public sealed record MailboxResponse(
    bool IsConfigured,
    string? EmailAddress,
    string Provider,
    string Status,
    DateTimeOffset? LastSyncedAt,
    string? LastError
)
{
    public static readonly MailboxResponse NotConfigured = new(
        false,
        null,
        "Gmail",
        "NotConfigured",
        null,
        null
    );
}
