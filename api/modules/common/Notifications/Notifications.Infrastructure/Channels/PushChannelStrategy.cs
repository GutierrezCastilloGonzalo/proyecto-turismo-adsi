using System.Net;
using System.Text.Json;
using Lib.Net.Http.WebPush;
using Lib.Net.Http.WebPush.Authentication;
using Messaging.Abstractions;
using Messaging.Abstractions.Channels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Notifications.Infrastructure.Options;
using Setup.Application.Common;
using Setup.Domain.Actions;
using DomainPushSubscription = Notifications.Domain.Entities.PushSubscription;
using WebPushSubscription = Lib.Net.Http.WebPush.PushSubscription;

namespace Notifications.Infrastructure.Channels;

public sealed class PushChannelStrategy(
    IUnitOfWork uow,
    IAccountsByGroupResolver groupResolver,
    IOptions<WebPushOptions> options,
    ILogger<PushChannelStrategy> logger
) : INotificationChannelStrategy
{
    public NotificationChannels Channel => NotificationChannels.Push;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public async Task SendAsync(
        Recipient recipient,
        ResolvedAudience audience,
        INotificationContext ctx,
        CancellationToken ct = default
    )
    {
        if (audience.Groups.Count == 0)
            return;

        var accountIds = (await groupResolver.ResolveAccountIdsAsync(audience.Groups, ct)).ToList();

        if (ctx.ActorUserId is { } actorId)
            accountIds.Remove(actorId);

        if (accountIds.Count == 0)
            return;

        var subscriptions = await uow.Query<DomainPushSubscription>()
            .Where(s => accountIds.Contains(s.AccountId))
            .ToListAsync(ct);

        if (subscriptions.Count == 0)
            return;

        var opts = options.Value;
        if (string.IsNullOrWhiteSpace(opts.PublicKey) || string.IsNullOrWhiteSpace(opts.PrivateKey))
        {
            return;
        }

        var client = new PushServiceClient
        {
            DefaultAuthentication = new VapidAuthentication(opts.PublicKey, opts.PrivateKey)
            {
                Subject = opts.Subject,
            },
        };

        var brandName = "Tourism Hub";
        var payload = BuildPayload(recipient, brandName);

        foreach (var sub in subscriptions)
        {
            try
            {
                var pushSub = new WebPushSubscription
                {
                    Endpoint = sub.Endpoint,
                    Keys = { ["p256dh"] = sub.P256dh, ["auth"] = sub.Auth },
                };

                var message = new PushMessage(payload) { Urgency = PushMessageUrgency.Normal };
                await client.RequestPushMessageDeliveryAsync(pushSub, message, ct);
            }
            catch (PushServiceClientException ex) when (ex.StatusCode == HttpStatusCode.Gone)
            {
                uow.Remove(sub);
                logger.LogInformation("Removed expired push subscription {Id}", sub.Id);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to send web push to subscription {SubId}", sub.Id);
            }
        }

        await uow.SaveChangesAsync(ct);
    }

    private static string BuildPayload(Recipient recipient, string brandName)
    {
        string? actionUrl = null;
        if (recipient.Action is LinkAction link)
            actionUrl = link.Url;

        return JsonSerializer.Serialize(
            new
            {
                title = brandName,
                body = recipient.Content.PlainText,
                actionUrl,
            },
            JsonOptions
        );
    }
}
