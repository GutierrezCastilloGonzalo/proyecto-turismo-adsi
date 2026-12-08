using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Auth.Domain.Entities;

public class Session : BaseEntity
{
    public const double RefreshThresholdRatio = 0.2;

    public Guid AccountId { get; private set; }
    public string IpAddress { get; private set; } = null!;
    public string? UserAgent { get; private set; }
    public bool IsPersistent { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }

    public bool IsExpired => DateTimeOffset.UtcNow >= ExpiresAt;
    public bool IsUsable => IsActive && RevokedAt is null && !IsExpired;

    private Session() { }

    internal Session(
        Guid accountId,
        string ipAddress,
        string? userAgent,
        TimeSpan lifetime,
        bool isPersistent
    )
    {
        DomainException.ThrowIf(accountId == Guid.Empty, "accountId inválido.");
        DomainException.ThrowIf(lifetime <= TimeSpan.Zero, "La duración de sesión es inválida.");

        AccountId = accountId;
        IpAddress = string.IsNullOrWhiteSpace(ipAddress) ? "unknown" : ipAddress.Trim();
        UserAgent = string.IsNullOrWhiteSpace(userAgent) ? null : userAgent.Trim();
        IsPersistent = isPersistent;
        CreatedAt = DateTimeOffset.UtcNow;
        ExpiresAt = CreatedAt.Add(lifetime);
    }

    public void Revoke()
    {
        if (RevokedAt is not null)
            return;
        RevokedAt = DateTimeOffset.UtcNow;
        SoftDelete();
    }

    public void Refresh(TimeSpan lifetime, TimeSpan absoluteLength)
    {
        DomainException.ThrowIf(!IsUsable, "La sesión no es usable.");
        DomainException.ThrowIf(lifetime <= TimeSpan.Zero, "La duración de sesión es inválida.");
        DomainException.ThrowIf(absoluteLength <= TimeSpan.Zero, "El tope absoluto es inválido.");

        var absoluteMax = CreatedAt.Add(absoluteLength);
        var next = DateTimeOffset.UtcNow.Add(lifetime);
        ExpiresAt = next > absoluteMax ? absoluteMax : next;
        TouchUpdatedAt();
    }

    /// <summary>
    /// True si la sesión usable le queda ≤ <paramref name="thresholdRatio"/> de
    /// <paramref name="duration"/> (sliding window; evita escribir en cada request).
    /// </summary>
    public bool ShouldRefresh(TimeSpan duration, double thresholdRatio = RefreshThresholdRatio)
    {
        if (!IsUsable)
            return false;

        if (thresholdRatio is <= 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(thresholdRatio));

        var remaining = ExpiresAt - DateTimeOffset.UtcNow;
        var refreshThreshold = TimeSpan.FromTicks((long)(duration.Ticks * thresholdRatio));
        return remaining <= refreshThreshold;
    }
}
