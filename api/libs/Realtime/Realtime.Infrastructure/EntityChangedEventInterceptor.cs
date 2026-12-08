using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Realtime.Abstractions;
using Realtime.Abstractions.Events;
using Setup.Application.Common;

namespace Realtime.Infrastructure;

/// <summary>
/// <c>SaveChangesInterceptor</c> that scans the <c>ChangeTracker</c> for added,
/// modified, or deleted entities implementing <see cref="IBroadcastable"/>,
/// collects the union of their <c>GetBroadcastPaths()</c>, and enqueues a single
/// consolidated <see cref="EntityChangedEvent"/> in the scoped
/// <see cref="IPostCommitEventBuffer"/>.
///
/// <para>
/// The buffer is drained by <c>PostCommitTransactionInterceptor</c> only after
/// the outer explicit transaction commits (or immediately if there is no outer
/// transaction). That means a rolled-back transaction never fires SignalR
/// invalidations for changes that never reached the database.
/// </para>
///
/// <para>
/// Consolidating paths into a single event (instead of one event per entity)
/// means the client receives a single <c>invalidate</c> broadcast per
/// <c>SaveChanges</c> call, minimizing noise. The frontend's query predicate
/// processes the whole path list in one pass.
/// </para>
/// </summary>
public sealed class EntityChangedEventInterceptor(
    IPostCommitEventBuffer buffer,
    IBroadcastSubscriptionRegistry subscriptionRegistry
) : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        CollectAndEnqueue(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result
    )
    {
        CollectAndEnqueue(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    private void CollectAndEnqueue(DbContext? context)
    {
        if (context is null)
            return;

        HashSet<string>? paths = null;

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State is EntityState.Unchanged or EntityState.Detached)
                continue;
            if (entry.Entity is not IBroadcastable broadcastable)
                continue;

            foreach (var path in broadcastable.GetBroadcastPaths())
            {
                paths ??= new HashSet<string>(StringComparer.Ordinal);
                paths.Add(path);
            }
        }

        if (paths is { Count: > 0 })
        {
            var expanded = subscriptionRegistry.Expand(paths);
            buffer.Enqueue(new EntityChangedEvent(expanded.ToArray()));
        }
    }
}
