using Messaging.Abstractions;
using Realtime.Abstractions;

namespace Messaging.Infrastructure;

/// <summary>
/// Default audience resolver that translates the <see cref="Audience"/> algebra
/// into SignalR group names and excluded connection IDs. Uses
/// <see cref="IUserConnectionTracker"/> to resolve <see cref="Audience.Self"/>
/// and <see cref="Audience.Except"/> clauses at the server side.
/// <para>
/// <see cref="Audience.Permission"/> requiere I/O contra Auth para enumerar las
/// cuentas que pueden actuar sobre el recurso. Se reusa
/// <see cref="IAccountsByGroupResolver"/> con el prefijo <c>perm:</c> y se
/// emiten <c>user:{id}</c> por cada cuenta resuelta — así Toast, Persistent,
/// Push y Email los procesan con el mismo flujo que las audiencias directas.
/// </para>
/// </summary>
public sealed class DefaultAudienceResolver(
    IUserConnectionTracker tracker,
    IAccountsByGroupResolver accountsByGroupResolver
) : IAudienceResolver
{
    public async Task<ResolvedAudience> ResolveAsync(
        Audience audience,
        INotificationContext ctx,
        CancellationToken ct = default
    )
    {
        var groups = new List<string>();
        var excluded = new List<string>();

        await ResolveAsync(audience, ctx, groups, excluded, ct);

        return new ResolvedAudience(groups, excluded);
    }

    private async Task ResolveAsync(
        Audience audience,
        INotificationContext ctx,
        List<string> groups,
        List<string> excluded,
        CancellationToken ct
    )
    {
        switch (audience)
        {
            case Audience.Self:
                if (ctx.ActorUserId is { } selfId)
                    groups.Add($"user:{selfId}");
                break;

            case Audience.AllUsers:
                groups.Add("all");
                break;

            case Audience.SpecificUser(var userId):
                groups.Add($"user:{userId}");
                break;

            case Audience.Role(var roleCode):
                groups.Add($"role:{roleCode}");
                break;

            case Audience.Branch(var branchId):
                groups.Add($"branch:{branchId}");
                break;

            case Audience.Organization(var orgId):
                groups.Add($"org:{orgId}");
                break;

            case Audience.Permission(var permBranchId, var resource, var action):
                // Expandimos acá (en vez de emitir un grupo "perm:..." crudo)
                // porque ToastChannelStrategy manda los groups directos a SignalR
                // y nadie está suscripto a "perm:...". Emitiendo "user:{id}"
                // todos los channels (Toast/Persistent/Push/Email) procesan igual.
                var ids = await accountsByGroupResolver.ResolveAccountIdsAsync(
                    [$"perm:{permBranchId}:{resource}:{action}"],
                    ct
                );
                foreach (var id in ids)
                    groups.Add($"user:{id}");
                break;

            case Audience.Except(var baseAudience, var excludedAudience):
                await ResolveAsync(baseAudience, ctx, groups, excluded, ct);
                ResolveExcluded(excludedAudience, ctx, excluded);
                break;

            case Audience.Union(var audiences):
                foreach (var a in audiences)
                    await ResolveAsync(a, ctx, groups, excluded, ct);
                break;
        }
    }

    private void ResolveExcluded(Audience audience, INotificationContext ctx, List<string> excluded)
    {
        switch (audience)
        {
            case Audience.Self:
                if (ctx.ActorUserId is { } selfId)
                    excluded.AddRange(tracker.GetConnectionsFor(selfId));
                break;

            case Audience.SpecificUser(var userId):
                excluded.AddRange(tracker.GetConnectionsFor(userId));
                break;

            case Audience.Union(var audiences):
                foreach (var a in audiences)
                    ResolveExcluded(a, ctx, excluded);
                break;
        }
    }
}
