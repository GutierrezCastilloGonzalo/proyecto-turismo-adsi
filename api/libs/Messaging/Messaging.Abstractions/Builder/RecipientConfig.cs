using Setup.Domain.Actions;

namespace Messaging.Abstractions;

/// <summary>
/// Internal config for a recipient. Content factory is deferred because
/// <see cref="INotificationContext"/> is only available at dispatch time.
/// </summary>
internal sealed record RecipientConfig(
    Audience Audience,
    Severity Severity,
    Func<INotificationContext, MessageContent> ContentFactory,
    ClientUserAction? Action = null
);

/// <summary>
/// Internal config for a Persistent channel recipient. Carries metadata
/// (category, type, priority) in addition to the base recipient fields.
/// </summary>
internal sealed record PersistentRecipientConfig(
    Audience Audience,
    Severity Severity,
    Func<INotificationContext, MessageContent> ContentFactory,
    NotificationCategory Category,
    ClientUserAction? Action = null,
    NotificationType Type = NotificationType.General,
    NotificationPriority Priority = NotificationPriority.Normal
);
