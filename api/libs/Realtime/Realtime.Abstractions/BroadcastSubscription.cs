using Microsoft.Extensions.DependencyInjection;

namespace Realtime.Abstractions;

/// <summary>
/// Configuration options accumulated during startup via
/// <c>AddBroadcastSubscription</c> calls. Read by the registry
/// implementation at construction time via IOptions.
/// </summary>
public sealed class BroadcastSubscriptionOptions
{
    public List<(string Source, string Dependent)> Subscriptions { get; } = [];
}

public static class BroadcastSubscriptionExtensions
{
    /// <summary>
    /// Registers a cross-module broadcast subscription: when <paramref name="sourcePath"/>
    /// is broadcast, also invalidate queries matching <paramref name="dependentPath"/>.
    /// <para>
    /// Call from each module's DependencyInjection to declare dependencies without
    /// coupling the source entity to the consumer. Example:
    /// <code>
    /// // In ExternalTransfer.Application/DependencyInjection.cs
    /// services.AddBroadcastSubscription(ApiPaths.Sales, ApiPaths.ExternalTransfers);
    /// </code>
    /// </para>
    /// </summary>
    public static IServiceCollection AddBroadcastSubscription(
        this IServiceCollection services,
        string sourcePath,
        string dependentPath
    )
    {
        services.Configure<BroadcastSubscriptionOptions>(options =>
            options.Subscriptions.Add((sourcePath, dependentPath))
        );
        return services;
    }
}
