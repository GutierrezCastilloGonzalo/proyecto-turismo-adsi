using Messaging.Abstractions;
using Messaging.Abstractions.Channels;

namespace Messaging.Infrastructure;

/// <summary>
/// <see cref="INotifier"/> implementation that dispatches recipients to their
/// respective channel strategies. Each channel list in <see cref="NotificationSpec"/>
/// is processed independently.
/// </summary>
public sealed class NotificationDispatcher(
    IEnumerable<INotificationChannelStrategy> strategies,
    IAudienceResolver audienceResolver,
    INotificationContext ctx
) : INotifier
{
    public async Task DispatchAsync(NotificationSpec spec, CancellationToken ct = default)
    {
        if (spec.Toast is { Count: > 0 } toasts)
            await DispatchChannel(toasts, NotificationChannels.Toast, ct);

        if (spec.Persistent is { Count: > 0 } persistent)
            await DispatchChannel(persistent, NotificationChannels.Persistent, ct);

        if (spec.Push is { Count: > 0 } push)
            await DispatchChannel(push, NotificationChannels.Push, ct);

        if (spec.Email is { Count: > 0 } email)
            await DispatchChannel(email, NotificationChannels.Email, ct);
    }

    private async Task DispatchChannel<TRecipient>(
        IReadOnlyList<TRecipient> recipients,
        NotificationChannels channel,
        CancellationToken ct
    )
        where TRecipient : Recipient
    {
        var strategy = strategies.FirstOrDefault(s => s.Channel == channel);
        if (strategy is null)
            return;

        foreach (var recipient in recipients)
        {
            var resolved = await audienceResolver.ResolveAsync(recipient.Audience, ctx, ct);

            if (resolved.Groups.Count == 0)
                continue;

            await strategy.SendAsync(recipient, resolved, ctx, ct);
        }
    }
}
