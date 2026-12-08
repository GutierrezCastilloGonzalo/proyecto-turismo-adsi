namespace Messaging.Abstractions.Channels;

/// <summary>
/// Strategy pattern for notification channels. Each implementation handles
/// delivery for one channel and declares which content types it supports.
/// The dispatcher iterates active strategies per recipient.
/// </summary>
public interface INotificationChannelStrategy
{
    NotificationChannels Channel { get; }

    bool Supports(MessageContent content) => content.SupportedChannels.HasFlag(Channel);

    Task SendAsync(
        Recipient recipient,
        ResolvedAudience audience,
        INotificationContext ctx,
        CancellationToken ct = default
    );
}
