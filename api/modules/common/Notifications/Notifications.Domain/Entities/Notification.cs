using Messaging.Abstractions;
using Setup.Domain.Actions;
using Setup.Domain.ValueObjects;

namespace Notifications.Domain.Entities;

/// <summary>
/// Persistent notification for the bell/inbox channel. Append-mostly:
/// only <see cref="IsRead"/> is mutable after creation.
/// </summary>
public sealed class Notification
{
    public Guid Id { get; private set; }
    public Guid AccountId { get; private set; }
    public MessageContent Content { get; private set; } = null!;
    public string Severity { get; private set; } = null!;
    public ClientUserAction? Action { get; private set; }
    public NotificationType Type { get; private set; } = NotificationType.General;
    public NotificationPriority Priority { get; private set; } = NotificationPriority.Normal;
    public string? Category { get; private set; }
    public string? Title { get; private set; }
    public ActorSnapshot? Actor { get; private set; }
    public bool IsRead { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>
    /// When set, the notification expires at this date and will be cleaned up
    /// by the maintenance job. When null, default retention rules apply
    /// (90 days if read, 365 days if unread).
    /// </summary>
    public DateTimeOffset? ExpiresAt { get; private set; }

    private Notification() { }

    public Notification(
        Guid accountId,
        MessageContent content,
        string severity,
        ClientUserAction? action = null,
        NotificationType type = NotificationType.General,
        NotificationPriority priority = NotificationPriority.Normal,
        string? category = null,
        string? title = null,
        ActorSnapshot? actor = null,
        DateTimeOffset? expiresAt = null
    )
    {
        Id = Guid.NewGuid();
        AccountId = accountId;
        Content = content;
        Severity = severity;
        Action = action;
        Type = type;
        Priority = priority;
        Category = category;
        Title = title;
        Actor = actor;
        IsRead = false;
        CreatedAt = DateTimeOffset.UtcNow;
        ExpiresAt = expiresAt;
    }

    public void MarkAsRead() => IsRead = true;
}
