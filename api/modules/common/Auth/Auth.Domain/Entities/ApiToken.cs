using Auth.Domain.Enums;
using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Auth.Domain.Entities;

/// <summary>Token opaco hasheado emitido para clientes Api (Mobile / Desktop / CLI / M2M).</summary>
public class ApiToken : BaseEntity
{
    public Guid AccountId { get; private set; }
    public Guid SessionId { get; private set; }
    public ApiTokenKind Kind { get; private set; }
    public string TokenHash { get; private set; } = null!;
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }

    public bool IsExpired => DateTimeOffset.UtcNow >= ExpiresAt;
    public bool IsUsable => IsActive && RevokedAt is null && !IsExpired;

    private ApiToken() { }

    public ApiToken(
        Guid accountId,
        Guid sessionId,
        ApiTokenKind kind,
        string tokenHash,
        DateTimeOffset expiresAt
    )
    {
        DomainException.ThrowIf(accountId == Guid.Empty, "accountId inválido.");
        DomainException.ThrowIf(sessionId == Guid.Empty, "sessionId inválido.");
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(tokenHash), "tokenHash obligatorio.");
        DomainException.ThrowIf(expiresAt <= DateTimeOffset.UtcNow, "expiresAt inválido.");

        AccountId = accountId;
        SessionId = sessionId;
        Kind = kind;
        TokenHash = tokenHash.Trim();
        ExpiresAt = expiresAt;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void Revoke()
    {
        if (RevokedAt is not null)
            return;
        RevokedAt = DateTimeOffset.UtcNow;
        SoftDelete();
    }
}
