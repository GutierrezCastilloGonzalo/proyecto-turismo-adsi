namespace Messaging.Abstractions;

/// <summary>
/// Ambient context about the actor who triggered the event. Used by
/// <see cref="IMessagingEvent.BuildEffect"/> to compose personalized
/// notification text (e.g., "{ActorFullName} creó la venta X").
///
/// <para>
/// Implemented in Messaging.Infrastructure by reading from
/// <c>ICurrentUserContext</c> (Setup.Application) and the HTTP context.
/// </para>
/// </summary>
public interface INotificationContext
{
    Guid? ActorUserId { get; }
    string? ActorFullName { get; }
    string? ActorEmail { get; }
    string? ActorAlias { get; }
    string? ActorOrgArea { get; }
    Guid? ActiveBranchId { get; }
    bool IsAuthenticated { get; }
    bool SuppressToasts => !IsAuthenticated;
}
