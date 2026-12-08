using MediatR;
using Messaging.Abstractions;
using Messaging.Abstractions.Channels;
using Messaging.Infrastructure.Channels;
using Microsoft.Extensions.DependencyInjection;

namespace Messaging.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the full Messaging stack: notification context, audience resolver,
    /// channel strategies, dispatcher, and the generic
    /// <see cref="GenericMessagingEventHandler{T}"/>.
    ///
    /// <para>
    /// Call this AFTER <c>AddRealtime()</c> since Messaging depends on
    /// <c>IRealtimeBroadcaster</c> and <c>IUserConnectionTracker</c>.
    /// </para>
    /// </summary>
    public static IServiceCollection AddMessaging(this IServiceCollection services)
    {
        // IHttpContextAccessor needed by HttpContextNotificationContext to reach
        // the original request scope when dispatching post-commit events in a new scope.
        services.AddHttpContextAccessor();

        // Ambient context about the actor — scoped, populated once per request.
        services.AddScoped<INotificationContext, HttpContextNotificationContext>();

        // Audience algebra → SignalR group resolution.
        services.AddScoped<IAudienceResolver, DefaultAudienceResolver>();

        // Channel strategies — each handles delivery for one channel.
        services.AddScoped<INotificationChannelStrategy, ToastChannelStrategy>();
        services.AddScoped<INotificationChannelStrategy, PersistentChannelStrategy>();
        services.AddScoped<INotificationChannelStrategy, EmailChannelStrategy>();

        // Dispatcher: iterates strategies per recipient.
        services.AddScoped<INotifier, NotificationDispatcher>();

        // Open-generic handler: auto-catches any IDomainEvent + IMessagingEvent.
        services.AddTransient(
            typeof(INotificationHandler<>),
            typeof(GenericMessagingEventHandler<>)
        );

        return services;
    }
}
