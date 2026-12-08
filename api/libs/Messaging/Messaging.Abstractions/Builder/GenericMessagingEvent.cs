using Setup.Domain.Events;

namespace Messaging.Abstractions;

/// <summary>
/// Domain event created by the fluent builder (<see cref="MessagingEvent.Build"/>).
/// Implements <see cref="IMessagingEvent"/> so <c>GenericMessagingEventHandler&lt;T&gt;</c>
/// processes it automatically — no dedicated handler needed.
///
/// <para>
/// Unlike typed events (e.g., <c>SaleStatusChangedEvent</c>), this event has no
/// identity — other handlers cannot specifically listen to it. Use typed events
/// when you need that capability.
/// </para>
/// </summary>
public sealed record GenericMessagingEvent : DomainEvent, IMessagingEvent
{
    internal IReadOnlyCollection<string> InvalidationPaths_ { get; init; } = [];
    internal IReadOnlyList<RecipientConfig> ToastRecipients_ { get; init; } = [];
    internal IReadOnlyList<PersistentRecipientConfig> PersistentRecipients_ { get; init; } = [];
    internal IReadOnlyList<RecipientConfig> PushRecipients_ { get; init; } = [];
    internal IReadOnlyList<RecipientConfig> EmailRecipients_ { get; init; } = [];

    internal GenericMessagingEvent(
        IReadOnlyCollection<string> invalidationPaths,
        IReadOnlyList<RecipientConfig> toastRecipients,
        IReadOnlyList<PersistentRecipientConfig> persistentRecipients,
        IReadOnlyList<RecipientConfig> pushRecipients,
        IReadOnlyList<RecipientConfig> emailRecipients
    )
    {
        InvalidationPaths_ = invalidationPaths;
        ToastRecipients_ = toastRecipients;
        PersistentRecipients_ = persistentRecipients;
        PushRecipients_ = pushRecipients;
        EmailRecipients_ = emailRecipients;
    }

    public MessagingEffect BuildEffect(INotificationContext ctx)
    {
        var spec = new NotificationSpec
        {
            Toast = Materialize(ToastRecipients_, ctx),
            Persistent = MaterializePersistent(PersistentRecipients_, ctx),
            Push = Materialize(PushRecipients_, ctx),
            Email = Materialize(EmailRecipients_, ctx),
        };

        return new()
        {
            InvalidationPaths = InvalidationPaths_,
            Notification = spec.HasRecipients ? spec : null,
        };
    }

    private static IReadOnlyList<Recipient>? Materialize(
        IReadOnlyList<RecipientConfig> configs,
        INotificationContext ctx
    ) =>
        configs.Count == 0
            ? null
            : configs
                .Select(r => new Recipient
                {
                    Audience = r.Audience,
                    Severity = r.Severity,
                    Content = r.ContentFactory(ctx),
                    Action = r.Action,
                })
                .ToList();

    private static IReadOnlyList<PersistentRecipient>? MaterializePersistent(
        IReadOnlyList<PersistentRecipientConfig> configs,
        INotificationContext ctx
    ) =>
        configs.Count == 0
            ? null
            : configs
                .Select(r => new PersistentRecipient
                {
                    Audience = r.Audience,
                    Severity = r.Severity,
                    Content = r.ContentFactory(ctx),
                    Action = r.Action,
                    Category = r.Category,
                    Type = r.Type,
                    Priority = r.Priority,
                })
                .ToList();
}
