namespace Messaging.Abstractions;

/// <summary>
/// Entry point for the generic realtime event builder. Use when you don't need
/// a dedicated typed event — builds the event inline from the handler.
///
/// <para>
/// Two approaches coexist:
/// <list type="bullet">
///   <item><b>Typed event</b> — <c>record MyEvent : DomainEvent, IMessagingEvent</c>.
///     Use when other handlers need to listen to the event, or the message logic
///     is complex (switch by status, conditional recipients).</item>
///   <item><b>Generic builder</b> — <c>MessagingEvent.Build(branchId).Toast(...).Create()</c>.
///     Use for the 80% simple cases where you just want a toast + maybe extra invalidation.</item>
/// </list>
/// </para>
/// </summary>
public static class MessagingEvent
{
    public static MessagingEventBuilder Build(Guid branchId) => new(branchId);
}
