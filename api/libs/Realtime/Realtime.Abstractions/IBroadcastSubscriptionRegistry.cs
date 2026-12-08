namespace Realtime.Abstractions;

/// <summary>
/// Registry for cross-module broadcast subscriptions. Each module can declare
/// that when a source path is invalidated, dependent paths should also be
/// included in the broadcast.
///
/// <para>
/// This allows modules to subscribe to changes from other modules without
/// coupling the source entity to the consumer. For example, ExternalTransfer
/// registers that it depends on Sales, so when a Payment is created (which
/// broadcasts "/api/sales"), the ExternalTransfer queries also get invalidated.
/// </para>
///
/// <para>
/// Registration happens at startup via <c>AddBroadcastSubscription</c> in each
/// module's DependencyInjection. The <c>EntityChangedEventInterceptor</c> uses
/// this registry to expand paths before enqueuing the broadcast event.
/// </para>
/// </summary>
public interface IBroadcastSubscriptionRegistry
{
    /// <summary>Expands a set of paths with all registered dependent paths.</summary>
    IReadOnlyCollection<string> Expand(IEnumerable<string> paths);
}
