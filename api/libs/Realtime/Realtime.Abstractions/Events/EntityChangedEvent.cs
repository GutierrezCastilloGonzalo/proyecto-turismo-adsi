using Setup.Domain.Events;

namespace Realtime.Abstractions.Events;

/// <summary>
/// Post-commit domain event that signals the realtime layer to broadcast a
/// cache-invalidation notice to connected clients. Consumed by
/// <c>EntityChangedEventHandler</c> in <c>Realtime.Infrastructure</c>.
///
/// <para>
/// <b>Contract with the frontend:</b> <see cref="Paths"/> contains substrings of
/// API paths (typically produced by <c>Setup.ApiPaths.ApiPaths</c> constants).
/// The frontend's <c>buildQueryKeyPredicate</c> helper filters TanStack Query
/// keys by these substrings, invalidating any query whose key contains any of
/// the given paths.
/// </para>
///
/// <para>
/// This event is broadcast GLOBALLY to the <c>"all"</c> SignalR group — cache
/// invalidation is not sensitive data, and every connected client benefits from
/// knowing that something changed.
/// </para>
/// </summary>
public sealed record EntityChangedEvent(IReadOnlyCollection<string> Paths)
    : DomainEvent,
        IEntityChangedEvent;
