using Microsoft.Extensions.Options;
using Realtime.Abstractions;

namespace Realtime.Infrastructure;

/// <summary>
/// Singleton registry that expands broadcast paths with cross-module
/// dependencies. Populated once from <see cref="BroadcastSubscriptionOptions"/>
/// at construction time (via IOptions).
/// </summary>
public sealed class BroadcastSubscriptionRegistry : IBroadcastSubscriptionRegistry
{
    private readonly Dictionary<string, HashSet<string>> _subscriptions = new(
        StringComparer.Ordinal
    );

    public BroadcastSubscriptionRegistry(IOptions<BroadcastSubscriptionOptions> options)
    {
        foreach (var (source, dependent) in options.Value.Subscriptions)
        {
            if (!_subscriptions.TryGetValue(source, out var dependents))
            {
                dependents = new HashSet<string>(StringComparer.Ordinal);
                _subscriptions[source] = dependents;
            }

            dependents.Add(dependent);
        }
    }

    public IReadOnlyCollection<string> Expand(IEnumerable<string> paths)
    {
        var expanded = new HashSet<string>(StringComparer.Ordinal);

        foreach (var path in paths)
        {
            expanded.Add(path);

            if (_subscriptions.TryGetValue(path, out var dependents))
            {
                foreach (var dep in dependents)
                    expanded.Add(dep);
            }
        }

        return expanded;
    }
}
