using System.Collections.Concurrent;
using Realtime.Abstractions;

namespace Realtime.Infrastructure;

/// <summary>
/// In-memory implementation of <see cref="IUserConnectionTracker"/>. Works for
/// a single backend instance. Registered as a singleton so all scoped hub
/// invocations share the same dictionary.
///
/// <para>
/// <b>Thread safety:</b> the outer <see cref="ConcurrentDictionary{TKey,TValue}"/>
/// handles concurrent access to the user → set map, and a per-user <c>lock</c>
/// serializes mutation of each inner <see cref="HashSet{T}"/>. Good enough for
/// MVP throughput.
/// </para>
///
/// <para>
/// <b>Cleanup:</b> <see cref="Unregister"/> removes the user entry entirely when
/// their last connection disconnects, avoiding memory growth with churn.
/// </para>
/// </summary>
public sealed class InMemoryUserConnectionTracker : IUserConnectionTracker
{
    private readonly ConcurrentDictionary<Guid, HashSet<string>> _connections = new();

    public void Register(Guid userId, string connectionId)
    {
        _connections.AddOrUpdate(
            userId,
            _ => [connectionId],
            (_, existing) =>
            {
                lock (existing)
                {
                    existing.Add(connectionId);
                }
                return existing;
            }
        );
    }

    public void Unregister(Guid userId, string connectionId)
    {
        if (!_connections.TryGetValue(userId, out var set))
            return;

        bool isEmpty;
        lock (set)
        {
            set.Remove(connectionId);
            isEmpty = set.Count == 0;
        }

        if (isEmpty)
            _connections.TryRemove(userId, out _);
    }

    public IReadOnlyCollection<string> GetConnectionsFor(Guid userId)
    {
        if (!_connections.TryGetValue(userId, out var set))
            return [];

        lock (set)
        {
            return set.ToArray();
        }
    }
}
