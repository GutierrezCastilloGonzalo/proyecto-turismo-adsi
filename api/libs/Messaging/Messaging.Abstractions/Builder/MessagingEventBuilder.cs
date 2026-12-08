namespace Messaging.Abstractions;

/// <summary>
/// Fluent builder for messaging events. Each channel method configures
/// recipients independently with channel-appropriate content and metadata.
/// </summary>
public sealed class MessagingEventBuilder
{
    private readonly Guid _branchId;
    private readonly List<string> _invalidationPaths = [];
    private readonly List<RecipientConfig> _toastRecipients = [];
    private readonly List<PersistentRecipientConfig> _persistentRecipients = [];
    private readonly List<RecipientConfig> _pushRecipients = [];
    private readonly List<RecipientConfig> _emailRecipients = [];

    internal MessagingEventBuilder(Guid branchId) => _branchId = branchId;

    /// <summary>Adds extra invalidation paths (cross-module, beyond entity-level IBroadcastable).</summary>
    public MessagingEventBuilder Invalidate(params string[] paths)
    {
        _invalidationPaths.AddRange(paths);
        return this;
    }

    /// <summary>Configures Toast channel recipients.</summary>
    public MessagingEventBuilder Toast(Action<RecipientBuilder> configure)
    {
        var builder = new RecipientBuilder(_branchId);
        configure(builder);
        _toastRecipients.AddRange(builder.Build());
        return this;
    }

    /// <summary>
    /// Configures Persistent (bell) channel recipients. Category is required — pull from
    /// <c>IBroadcastable.NotificationCategory</c> or static <c>NotificationCategories</c>.
    /// </summary>
    public MessagingEventBuilder Persistent(
        NotificationCategory category,
        Action<PersistentRecipientBuilder> configure
    )
    {
        var builder = new PersistentRecipientBuilder(_branchId, category);
        configure(builder);
        _persistentRecipients.AddRange(builder.Build());
        return this;
    }

    /// <summary>Configures Push channel recipients.</summary>
    public MessagingEventBuilder Push(Action<RecipientBuilder> configure)
    {
        var builder = new RecipientBuilder(_branchId);
        configure(builder);
        _pushRecipients.AddRange(builder.Build());
        return this;
    }

    /// <summary>Configures Email channel recipients.</summary>
    public MessagingEventBuilder Email(Action<RecipientBuilder> configure)
    {
        var builder = new RecipientBuilder(_branchId);
        configure(builder);
        _emailRecipients.AddRange(builder.Build());
        return this;
    }

    /// <summary>
    /// Creates a <see cref="GenericMessagingEvent"/> domain event.
    /// Pass to <c>entity.AddDomainEvent(...)</c>.
    /// </summary>
    public GenericMessagingEvent Create() =>
        new(
            _invalidationPaths.Count > 0 ? _invalidationPaths.ToArray() : [],
            _toastRecipients.ToArray(),
            _persistentRecipients.ToArray(),
            _pushRecipients.ToArray(),
            _emailRecipients.ToArray()
        );

    /// <summary>
    /// Materializes into a <see cref="NotificationSpec"/> directly (for typed events).
    /// Use inside <c>IMessagingEvent.BuildEffect(ctx)</c> when the event carries
    /// domain identity but delegates notification config to the builder.
    /// </summary>
    public NotificationSpec CreateSpec(INotificationContext ctx) =>
        new()
        {
            Toast = Materialize(_toastRecipients, ctx),
            Persistent = MaterializePersistent(_persistentRecipients, ctx),
            Push = Materialize(_pushRecipients, ctx),
            Email = Materialize(_emailRecipients, ctx),
        };

    private static IReadOnlyList<Recipient>? Materialize(
        List<RecipientConfig> configs,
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
        List<PersistentRecipientConfig> configs,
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
