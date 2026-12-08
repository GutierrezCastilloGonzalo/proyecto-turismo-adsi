namespace Messaging.Abstractions;

/// <summary>
/// Interface for domain events that declare their realtime effects: cache
/// invalidation paths and/or notifications. Implemented directly on the event
/// record so all configuration lives in one place.
///
/// <para>
/// Processed automatically by <c>GenericMessagingEventHandler&lt;T&gt;</c> —
/// no per-event handler boilerplate needed.
/// </para>
///
/// <para>
/// For complex cases that require external data (e.g., fetching a guardian's
/// name), use a dedicated <c>INotificationHandler&lt;TEvent&gt;</c> in the
/// module's Application layer instead. The event should NOT implement this
/// interface in that case.
/// </para>
/// </summary>
public interface IMessagingEvent
{
    MessagingEffect BuildEffect(INotificationContext ctx);
}
