namespace Notifications.Domain.Entities;

/// <summary>
/// Stores a browser push subscription for a user account. Created when the
/// user accepts the "Allow notifications?" prompt and the frontend sends the
/// subscription data to the backend.
/// </summary>
public sealed class PushSubscription
{
    public Guid Id { get; private set; }
    public Guid AccountId { get; private set; }
    public string Endpoint { get; private set; } = null!;
    public string P256dh { get; private set; } = null!;
    public string Auth { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }

    private PushSubscription() { }

    public PushSubscription(Guid accountId, string endpoint, string p256dh, string auth)
    {
        if (accountId == Guid.Empty)
            throw new ArgumentException("AccountId cannot be empty.", nameof(accountId));
        ArgumentException.ThrowIfNullOrWhiteSpace(endpoint);
        ArgumentException.ThrowIfNullOrWhiteSpace(p256dh);
        ArgumentException.ThrowIfNullOrWhiteSpace(auth);

        Id = Guid.NewGuid();
        AccountId = accountId;
        Endpoint = endpoint;
        P256dh = p256dh;
        Auth = auth;
        CreatedAt = DateTimeOffset.UtcNow;
    }
}
