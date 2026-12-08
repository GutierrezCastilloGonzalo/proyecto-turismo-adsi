using Microsoft.AspNetCore.SignalR;
using Realtime.Abstractions;
using Realtime.Abstractions.Payloads;

namespace Realtime.Infrastructure;

/// <summary>
/// <see cref="IRealtimeBroadcaster"/> implementation backed by SignalR
/// <see cref="IHubContext{RealtimeHub}"/>. Wraps the hub API so the rest of the
/// system does not need to know about SignalR specifics.
///
/// <para>
/// The client method names <c>"invalidate"</c> and <c>"notify"</c> are the only
/// two contracts the frontend listens to. Both map 1:1 to the two methods of
/// <see cref="IRealtimeBroadcaster"/>.
/// </para>
/// </summary>
public sealed class SignalRBroadcaster(IHubContext<RealtimeHub> hub) : IRealtimeBroadcaster
{
    public const string InvalidateMethod = "invalidate";
    public const string NotifyMethod = "notify";

    public Task SendInvalidateAsync(
        IReadOnlyCollection<string> paths,
        IReadOnlyCollection<string>? excludedConnectionIds = null,
        CancellationToken ct = default
    )
    {
        if (paths.Count == 0)
            return Task.CompletedTask;

        var excluded =
            excludedConnectionIds as IReadOnlyList<string> ?? [.. excludedConnectionIds ?? []];

        var clients =
            excluded.Count > 0
                ? hub.Clients.GroupExcept(RealtimeHub.GroupAll, excluded)
                : hub.Clients.Group(RealtimeHub.GroupAll);

        return clients.SendAsync(InvalidateMethod, new InvalidatePayload(paths), ct);
    }

    public async Task SendNotifyAsync(
        IReadOnlyCollection<string> targetGroups,
        NotifyPayload payload,
        IReadOnlyCollection<string>? excludedConnectionIds = null,
        CancellationToken ct = default
    )
    {
        if (targetGroups.Count == 0)
            return;

        var excluded =
            excludedConnectionIds as IReadOnlyList<string> ?? [.. excludedConnectionIds ?? []];

        // Single-group fast path — most common audience resolution yields one group.
        if (targetGroups.Count == 1)
        {
            var group = System.Linq.Enumerable.First(targetGroups);
            var clients =
                excluded.Count > 0
                    ? hub.Clients.GroupExcept(group, excluded)
                    : hub.Clients.Group(group);
            await clients.SendAsync(NotifyMethod, payload, ct);
            return;
        }

        // Multi-group fan-out. SignalR has no native "send to many groups with
        // exclusion", so we iterate. The audience resolver is expected to produce
        // disjoint groups; if it ever produces overlapping ones, client-side
        // dedup-by-groupKey should catch duplicates.
        foreach (var group in targetGroups)
        {
            var clients =
                excluded.Count > 0
                    ? hub.Clients.GroupExcept(group, excluded)
                    : hub.Clients.Group(group);
            await clients.SendAsync(NotifyMethod, payload, ct);
        }
    }
}
