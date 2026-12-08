using Messaging.Abstractions;
using Messaging.Abstractions.Channels;
using Realtime.Abstractions;
using Setup.Domain.ValueObjects;

namespace Messaging.Infrastructure.Channels;

public sealed class PersistentChannelStrategy(
    IPersistentNotificationSink? sink,
    IAccountsByGroupResolver groupResolver,
    IRealtimeBroadcaster broadcaster
) : INotificationChannelStrategy
{
    public NotificationChannels Channel => NotificationChannels.Persistent;

    public async Task SendAsync(
        Recipient recipient,
        ResolvedAudience audience,
        INotificationContext ctx,
        CancellationToken ct = default
    )
    {
        if (sink is null || recipient is not PersistentRecipient pr || audience.Groups.Count == 0)
            return;

        // Resolve all group types (user, branch, role, all) to account IDs
        var accountIds = await groupResolver.ResolveAccountIdsAsync(audience.Groups, ct);

        // Except(Self): ExcludedConnectionIds solo sirve para SignalR/toast.
        // En persistente hay que excluir por accountId aunque el actor no tenga
        // conexión hub activa (si no, se duplica ToSelf + ToBranchExceptSelf).
        if (ShouldExcludeActorAccount(recipient.Audience) && ctx.ActorUserId is { } actorId)
            accountIds = accountIds.Where(id => id != actorId).ToList();

        if (accountIds.Count == 0)
            return;

        var severity = pr.Severity.ToString().ToLowerInvariant();
        var title = pr.Content is ComposedContent c ? c.Title : null;
        var actor = ctx is { IsAuthenticated: true, ActorUserId: { } uid }
            ? new ActorSnapshot(
                uid,
                ctx.ActorEmail ?? "",
                ctx.ActorFullName,
                ctx.ActorAlias,
                ctx.ActorOrgArea
            )
            : null;

        var entries = accountIds
            .Select(id => new PersistentNotificationEntry(
                id,
                pr.Content,
                severity,
                pr.Action,
                pr.Type,
                pr.Priority,
                pr.Category.Code,
                title,
                actor
            ))
            .ToList();

        await sink.PersistAsync(entries, ct);
        await broadcaster.SendInvalidateAsync(["/api/notifications"], ct: ct);
    }

    private static bool ShouldExcludeActorAccount(Audience audience) =>
        audience switch
        {
            Audience.Except(_, Audience.Self) => true,
            Audience.Except(_, Audience.Union union) => union.Audiences.Any(a =>
                a is Audience.Self
            ),
            _ => false,
        };
}
