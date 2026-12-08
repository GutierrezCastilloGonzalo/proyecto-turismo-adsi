using Markdig;
using Messaging.Abstractions;
using Messaging.Abstractions.Channels;
using Realtime.Abstractions;
using Realtime.Abstractions.Payloads;
using Setup.Domain.Actions;

namespace Messaging.Infrastructure.Channels;

public sealed class ToastChannelStrategy(IRealtimeBroadcaster broadcaster)
    : INotificationChannelStrategy
{
    public NotificationChannels Channel => NotificationChannels.Toast;

    public async Task SendAsync(
        Recipient recipient,
        ResolvedAudience audience,
        INotificationContext ctx,
        CancellationToken ct = default
    )
    {
        if (audience.Groups.Count == 0)
            return;

        var payload = new NotifyPayload(
            new
            {
                severity = recipient.Severity.ToString().ToLowerInvariant(),
                content = SerializeContent(recipient.Content),
                action = recipient.Action is LinkAction link
                    ? new { url = link.Url, label = link.Label }
                    : null,
            }
        );

        await broadcaster.SendNotifyAsync(
            audience.Groups,
            payload,
            audience.ExcludedConnectionIds.Count > 0 ? audience.ExcludedConnectionIds : null,
            ct
        );
    }

    private static object SerializeContent(MessageContent content) =>
        content switch
        {
            SimpleContent simple => new
            {
                type = "simple",
                text = simple.Text,
                simple.PlainText,
            },
            ComposedContent composed => new
            {
                type = "composed",
                title = composed.Title,
                description = composed.Description,
                actionLabel = composed.ActionLabel,
                actionUrl = composed.ActionUrl,
                icon = composed.Icon,
                composed.PlainText,
            },
            MarkdownContent md => new
            {
                type = "markdown",
                text = md.Text,
                md.PlainText,
            },
            RichTextContent rich => new
            {
                type = "richtext",
                document = rich.Document,
                rich.PlainText,
            },
            _ => new
            {
                type = "simple",
                text = content.PlainText,
                content.PlainText,
            },
        };
}
