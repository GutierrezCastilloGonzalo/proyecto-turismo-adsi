using Setup.Domain.Actions;
using Setup.Domain.ValueObjects;

namespace Messaging.Abstractions;

/// <summary>
/// Persists notification entries for the Persistent (bell) channel.
/// Implemented in the Notifications module's Infrastructure layer.
/// </summary>
public interface IPersistentNotificationSink
{
    Task<IReadOnlyList<Guid>> PersistAsync(
        IReadOnlyList<PersistentNotificationEntry> entries,
        CancellationToken ct = default
    );
}

/// <summary>
/// DTO passed from the notifier to the sink. Carries the <see cref="MessageContent"/>
/// directly — the sink maps it to the persistence VO (<c>NotificationContent</c>).
/// </summary>
public sealed record PersistentNotificationEntry(
    Guid AccountId,
    MessageContent Content,
    string Severity,
    ClientUserAction? Action,
    NotificationType Type = NotificationType.General,
    NotificationPriority Priority = NotificationPriority.Normal,
    string? Category = null,
    string? Title = null,
    ActorSnapshot? Actor = null,
    DateTimeOffset? ExpiresAt = null
);
