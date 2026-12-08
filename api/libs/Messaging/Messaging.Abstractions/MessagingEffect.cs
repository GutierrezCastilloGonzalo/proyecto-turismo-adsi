namespace Messaging.Abstractions;

/// <summary>
/// Composite result of <see cref="IMessagingEvent.BuildEffect"/>. Contains both
/// cache invalidation paths and an optional notification spec. Either or both
/// can be populated — the generic handler processes each non-empty part.
/// </summary>
public sealed record MessagingEffect
{
    /// <summary>
    /// Extra invalidation paths beyond what the entity's <c>IBroadcastable</c>
    /// already declares. Typically cross-module paths that only apply to this
    /// specific operation (e.g., reports dashboard when a sale is cancelled).
    /// </summary>
    public IReadOnlyCollection<string> InvalidationPaths { get; init; } = [];

    /// <summary>
    /// Notification to dispatch through configured channels (toast, email, etc.).
    /// Null means no notification for this event.
    /// </summary>
    public NotificationSpec? Notification { get; init; }
}
