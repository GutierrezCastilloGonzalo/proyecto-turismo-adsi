using Realtime.Abstractions.Payloads;

namespace Realtime.Abstractions;

/// <summary>
/// Abstraction over the real-time transport layer. The concrete implementation
/// in <c>Realtime.Infrastructure</c> uses SignalR groups; a future
/// <c>RedisRealtimeBroadcaster</c> could fan-out via Redis pub/sub for scale-out.
///
/// <para>
/// Two delivery methods matching two SignalR client-side handlers:
/// <list type="bullet">
///   <item><c>invalidate</c> — broadcast cache invalidation to all connected clients.</item>
///   <item><c>notify</c> — send a targeted notification payload to specific groups,
///     optionally excluding certain connections (for <c>Audience.Except</c> cases).</item>
/// </list>
/// </para>
/// </summary>
public interface IRealtimeBroadcaster
{
    /// <summary>
    /// Broadcasts a cache invalidation to the global <c>"all"</c> group. Every
    /// connected client receives it and invalidates matching TanStack Query keys.
    /// </summary>
    Task SendInvalidateAsync(
        IReadOnlyCollection<string> paths,
        IReadOnlyCollection<string>? excludedConnectionIds = null,
        CancellationToken ct = default
    );

    /// <summary>
    /// Sends a notification payload to one or more SignalR groups, optionally
    /// excluding specific connection IDs. Used by the Messaging layer's audience
    /// resolver to deliver per-recipient content with server-side filtering
    /// (e.g., "everyone in branch X except the actor's own connections").
    /// </summary>
    Task SendNotifyAsync(
        IReadOnlyCollection<string> targetGroups,
        NotifyPayload payload,
        IReadOnlyCollection<string>? excludedConnectionIds = null,
        CancellationToken ct = default
    );
}
