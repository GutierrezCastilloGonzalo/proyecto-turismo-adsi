using MediatR;
using Messaging.Abstractions;
using Realtime.Abstractions;
using Setup.Domain.Events;

namespace Messaging.Infrastructure;

/// <summary>
/// Open-generic MediatR handler that catches any domain event implementing
/// <see cref="IMessagingEvent"/> and processes both concerns:
/// <list type="bullet">
///   <item>Extra invalidation paths → broadcast via <see cref="IRealtimeBroadcaster"/>.</item>
///   <item>Notification spec → dispatch via <see cref="INotifier"/>.</item>
/// </list>
///
/// <para>
/// This handler runs post-commit (domain events are dispatched after the
/// transaction commits), so invalidation paths are broadcast immediately
/// rather than buffered.
/// </para>
/// </summary>
public sealed class GenericMessagingEventHandler<T>(
    INotifier notifier,
    IRealtimeBroadcaster broadcaster,
    INotificationContext ctx
) : INotificationHandler<T>
    where T : IDomainEvent, IMessagingEvent
{
    public async Task Handle(T notification, CancellationToken cancellationToken)
    {
        var effect = notification.BuildEffect(ctx);

        if (effect.InvalidationPaths.Count > 0)
            await broadcaster.SendInvalidateAsync(effect.InvalidationPaths, ct: cancellationToken);

        if (effect.Notification is { } spec && !ctx.SuppressToasts)
            await notifier.DispatchAsync(spec, cancellationToken);
    }
}
