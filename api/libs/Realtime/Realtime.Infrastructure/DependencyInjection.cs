using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Realtime.Abstractions;
using Realtime.Abstractions.Events;
using Realtime.Infrastructure.Handlers;
using Setup.Domain.Events;

namespace Realtime.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the full Realtime stack: SignalR, user connection tracker,
    /// broadcaster, entity changed event handler, and broadcast subscription
    /// registry for cross-module cache invalidation.
    /// </summary>
    public static IServiceCollection AddRealtime(this IServiceCollection services)
    {
        services.AddSignalR();

        // Broadcast subscription registry — singleton, reads accumulated
        // subscriptions from IOptions<BroadcastSubscriptionOptions> at
        // construction time. Subscriptions are registered by each module
        // via AddBroadcastSubscription (in Realtime.Abstractions).
        services.TryAddSingleton<IBroadcastSubscriptionRegistry, BroadcastSubscriptionRegistry>();

        services.AddSingleton<IUserConnectionTracker, InMemoryUserConnectionTracker>();
        services.AddScoped<IRealtimeBroadcaster, SignalRBroadcaster>();
        services.AddScoped<INotificationHandler<EntityChangedEvent>, EntityChangedEventHandler>();
        services.AddScoped<
            INotificationHandler<ConsolidatedEntityChangedEvent>,
            EntityChangedEventHandler
        >();
        services.AddScoped<EntityChangedEventInterceptor>();

        return services;
    }
}
