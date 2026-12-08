using MediatR;
using Messaging.Abstractions;
using Realtime.Abstractions;
using Realtime.Abstractions.Events;
using Setup.Domain.Events;

namespace Realtime.Infrastructure.Handlers;

/// <summary>
/// Handles both <see cref="EntityChangedEvent"/> (from the interceptor) and
/// <see cref="ConsolidatedEntityChangedEvent"/> (merged by the post-commit drain).
/// Broadcasts invalidation to all clients except the actor's own connections,
/// since the actor already invalidates queries client-side after mutations.
/// </summary>
public sealed class EntityChangedEventHandler(
    IRealtimeBroadcaster broadcaster,
    IUserConnectionTracker tracker,
    INotificationContext ctx
) : INotificationHandler<EntityChangedEvent>, INotificationHandler<ConsolidatedEntityChangedEvent>
{
    public Task Handle(EntityChangedEvent notification, CancellationToken ct) =>
        BroadcastExcludingActor(notification.Paths, ct);

    public Task Handle(ConsolidatedEntityChangedEvent notification, CancellationToken ct) =>
        BroadcastExcludingActor(notification.Paths, ct);

    private Task BroadcastExcludingActor(IReadOnlyCollection<string> paths, CancellationToken ct)
    {
        IReadOnlyCollection<string>? excluded = null;

        if (ctx.ActorUserId is { } actorId)
        {
            var connections = tracker.GetConnectionsFor(actorId);
            if (connections.Count > 0)
                excluded = connections;
        }

        return broadcaster.SendInvalidateAsync(paths, excluded, ct);
    }
}
