using Setup.Domain.Actions;

namespace Messaging.Abstractions;

/// <summary>
/// A single recipient entry. Each recipient has its own audience, severity, and
/// content — enabling first-person vs third-person text in the same notification.
/// Used by Toast, Push, and Email channels. Persistent uses <see cref="PersistentRecipient"/>.
/// </summary>
public record Recipient
{
    public required Audience Audience { get; init; }
    public Severity Severity { get; init; } = Severity.Info;
    public required MessageContent Content { get; init; }
    public ClientUserAction? Action { get; init; }
}

/// <summary>
/// Recipient for the Persistent (bell/inbox) channel. Extends <see cref="Recipient"/>
/// with metadata for categorization, prioritization, and notification type.
/// </summary>
public record PersistentRecipient : Recipient
{
    public required NotificationCategory Category { get; init; }
    public NotificationType Type { get; init; } = NotificationType.General;
    public NotificationPriority Priority { get; init; } = NotificationPriority.Normal;
}
