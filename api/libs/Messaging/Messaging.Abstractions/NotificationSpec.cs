namespace Messaging.Abstractions;

/// <summary>
/// Complete specification of a notification to dispatch. Each channel has its own
/// recipient list with channel-appropriate content and metadata.
/// Built by domain events (via <see cref="IMessagingEvent.BuildEffect"/>) or
/// by the fluent builder (<see cref="MessagingEvent.Build"/>).
/// </summary>
public sealed record NotificationSpec
{
    public IReadOnlyList<Recipient>? Toast { get; init; }
    public IReadOnlyList<PersistentRecipient>? Persistent { get; init; }
    public IReadOnlyList<Recipient>? Push { get; init; }
    public IReadOnlyList<Recipient>? Email { get; init; }

    /// <summary>Optional key for deduplication/grouping in the persistent bell (future).</summary>
    public string? GroupKey { get; init; }

    /// <summary>True if any channel has recipients.</summary>
    internal bool HasRecipients =>
        Toast is { Count: > 0 }
        || Persistent is { Count: > 0 }
        || Push is { Count: > 0 }
        || Email is { Count: > 0 };
}
