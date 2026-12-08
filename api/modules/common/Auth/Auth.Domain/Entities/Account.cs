using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Auth.Domain.Entities;

/// <summary>Cuenta de autenticación (login). Ortogonal a cualquier ficha civil.</summary>
public class Account : AggregateRoot
{
    public string Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public Guid? PersonId { get; private set; }
    public bool MustChangePassword { get; private set; }
    public bool IsSystemSeed { get; private set; }
    public int AccessFailedCount { get; private set; }
    public DateTimeOffset? LockoutEnd { get; private set; }

    /// <summary>Nonce one-time del último reset pedido (null = sin reset pendiente).</summary>
    public string? PasswordResetNonce { get; private set; }

    private readonly List<Session> _sessions = [];
    public IReadOnlyCollection<Session> Sessions => _sessions.AsReadOnly();

    private Account() { }

    public Account(string email, string passwordHash)
    {
        SetEmail(email);
        SetPasswordHash(passwordHash);
        MustChangePassword = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void LinkToPerson(Guid personId)
    {
        DomainException.ThrowIf(personId == Guid.Empty, "personId inválido.");
        DomainException.ThrowIf(
            PersonId is not null && PersonId != personId,
            "La cuenta ya está vinculada a otra persona."
        );
        PersonId = personId;
        TouchUpdatedAt();
    }

    public void UnlinkPerson()
    {
        PersonId = null;
        TouchUpdatedAt();
    }

    public void UpdateEmail(string email)
    {
        SetEmail(email);
        TouchUpdatedAt();
    }

    public void SetPasswordHash(string passwordHash)
    {
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(passwordHash),
            "El hash de contraseña es obligatorio."
        );
        PasswordHash = passwordHash;
        TouchUpdatedAt();
    }

    public void ClearMustChangePassword()
    {
        MustChangePassword = false;
        TouchUpdatedAt();
    }

    public void MarkAsSystemSeed()
    {
        IsSystemSeed = true;
        TouchUpdatedAt();
    }

    public void Deactivate()
    {
        SoftDelete();
        RevokeAllSessions();
    }

    public void Activate()
    {
        Restore();
        TouchUpdatedAt();
    }

    public Session StartSession(
        string ipAddress,
        string? userAgent,
        TimeSpan lifetime,
        bool isPersistent
    )
    {
        DomainException.ThrowIf(!IsActive, "La cuenta está desactivada.");
        var session = new Session(Id, ipAddress, userAgent, lifetime, isPersistent);
        _sessions.Add(session);
        return session;
    }

    public void RevokeAllSessions()
    {
        foreach (var session in _sessions.Where(s => s.IsActive))
            session.Revoke();
        TouchUpdatedAt();
    }

    public bool IsLockedOut(DateTimeOffset now) => LockoutEnd.HasValue && LockoutEnd.Value > now;

    public void RecordFailedLogin(int maxFailedAttempts = 5, TimeSpan? lockoutDuration = null)
    {
        AccessFailedCount++;
        if (AccessFailedCount >= maxFailedAttempts)
        {
            var duration = lockoutDuration ?? TimeSpan.FromMinutes(15);
            LockoutEnd = DateTimeOffset.UtcNow.Add(duration);
        }
        TouchUpdatedAt();
    }

    public void ResetFailedLogin()
    {
        if (AccessFailedCount == 0 && LockoutEnd is null)
            return;

        AccessFailedCount = 0;
        LockoutEnd = null;
        TouchUpdatedAt();
    }

    public void SetPasswordResetNonce(string nonce)
    {
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(nonce), "Nonce inválido.");
        PasswordResetNonce = nonce;
        TouchUpdatedAt();
    }

    public void ClearPasswordResetNonce()
    {
        PasswordResetNonce = null;
        TouchUpdatedAt();
    }

    private void SetEmail(string email)
    {
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(email), "El email es obligatorio.");
        DomainException.ThrowIf(!email.Contains('@'), "El email no es válido.");
        Email = email.Trim().ToLowerInvariant();
    }
}
