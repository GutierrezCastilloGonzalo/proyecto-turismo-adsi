using Correspondence.Domain.Enums;
using Realtime.Abstractions;
using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Correspondence.Domain.Entities;

/// <summary>
/// Buzón de correo conectado por un asesor (self-service, 1:1 con Account). La contraseña
/// de aplicación se guarda cifrada (Data Protection); esta entidad nunca ve el texto plano.
/// </summary>
public sealed class MailboxAccount : BaseEntity, IBroadcastable
{
    public IReadOnlyCollection<string> GetBroadcastPaths() => ["/api/correspondence/mailbox"];

    public Guid AccountId { get; private set; }
    public string EmailAddress { get; private set; } = null!;
    public MailProvider Provider { get; private set; }
    public string EncryptedAppPassword { get; private set; } = null!;
    public MailboxStatus Status { get; private set; }
    public uint? LastSyncUid { get; private set; }
    public DateTimeOffset? LastSyncedAt { get; private set; }
    public string? LastError { get; private set; }

    private MailboxAccount() { }

    private MailboxAccount(
        Guid accountId,
        string emailAddress,
        string encryptedAppPassword,
        MailProvider provider
    )
    {
        DomainException.ThrowIf(accountId == Guid.Empty, "La cuenta es obligatoria.");
        AccountId = accountId;
        Provider = provider;
        ApplyCredentials(emailAddress, encryptedAppPassword);
        Status = MailboxStatus.Active;
        CreatedAt = DateTimeOffset.UtcNow;
        IsActive = true;
    }

    public static MailboxAccount Connect(
        Guid accountId,
        string emailAddress,
        string encryptedAppPassword,
        MailProvider provider = MailProvider.Gmail
    ) => new(accountId, emailAddress, encryptedAppPassword, provider);

    /// <summary>Reemplaza correo/credencial (reconexión) y vuelve a marcar el buzón como activo.</summary>
    public void UpdateCredentials(string emailAddress, string encryptedAppPassword)
    {
        // Si el correo cambia, el cursor de sincronización (LastSyncUid) queda apuntando a un
        // UID de OTRO buzón de IMAP — los UID no son comparables entre buzones distintos (cada
        // uno tiene su propio UIDVALIDITY). Reusarlo haría que FetchNewMessagesAsync busque un
        // rango que el buzón nuevo puede no alcanzar nunca, perdiendo su historial silenciosamente.
        // Reconectar el MISMO correo (p. ej. tras rotar la contraseña de aplicación) sí debe
        // conservarlo, para no perder ni reprocesar mensajes de por medio.
        if (
            !string.Equals(
                EmailAddress,
                emailAddress.Trim().ToLowerInvariant(),
                StringComparison.Ordinal
            )
        )
        {
            LastSyncUid = null;
            LastSyncedAt = null;
        }

        ApplyCredentials(emailAddress, encryptedAppPassword);
        Status = MailboxStatus.Active;
        LastError = null;
        TouchUpdatedAt();
    }

    public void MarkInvalid(string error)
    {
        Status = MailboxStatus.Invalid;
        LastError = Require(error, 1_000, nameof(error));
        TouchUpdatedAt();
    }

    public void MarkActive()
    {
        Status = MailboxStatus.Active;
        LastError = null;
        TouchUpdatedAt();
    }

    /// <summary>Borra la credencial cifrada y deja de sondear el buzón; conserva el histórico.</summary>
    public void Disconnect()
    {
        Status = MailboxStatus.Disabled;
        EncryptedAppPassword = string.Empty;
        TouchUpdatedAt();
    }

    public void RecordSync(uint? lastSyncUid, DateTimeOffset syncedAt)
    {
        if (lastSyncUid.HasValue)
            LastSyncUid = lastSyncUid;
        LastSyncedAt = syncedAt;
        TouchUpdatedAt(syncedAt);
    }

    private void ApplyCredentials(string emailAddress, string encryptedAppPassword)
    {
        EmailAddress = Require(emailAddress, 320, nameof(emailAddress)).ToLowerInvariant();
        DomainException.ThrowIf(!EmailAddress.Contains('@'), "El correo no es válido.");
        EncryptedAppPassword = Require(encryptedAppPassword, 4_000, nameof(encryptedAppPassword));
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
}
