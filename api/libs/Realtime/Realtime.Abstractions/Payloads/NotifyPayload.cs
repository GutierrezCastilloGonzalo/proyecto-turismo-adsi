namespace Realtime.Abstractions.Payloads;

/// <summary>
/// Minimal envelope delivered to the frontend on the <c>"notify"</c> SignalR method.
/// Realtime.Abstractions intentionally does NOT define the shape of <see cref="Content"/> —
/// that is the <c>libs/Messaging</c> layer's responsibility. Realtime only transports.
///
/// <para>
/// Typical use from Messaging:
/// <code>
/// await broadcaster.SendNotifyAsync(
///     groups,
///     new NotifyPayload(messagingNotificationObject),
///     excludedConnectionIds: excluded,
///     ct);
/// </code>
/// </para>
/// </summary>
public sealed record NotifyPayload(object Content);
