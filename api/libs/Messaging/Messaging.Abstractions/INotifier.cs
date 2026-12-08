namespace Messaging.Abstractions;

/// <summary>
/// Dispatches a <see cref="NotificationSpec"/> through the configured channels.
/// For each <see cref="Recipient"/>, resolves the audience, serializes the content,
/// and delegates to the transport layer (SignalR via <c>IRealtimeBroadcaster</c>).
/// </summary>
public interface INotifier
{
    Task DispatchAsync(NotificationSpec spec, CancellationToken ct = default);
}
