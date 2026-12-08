using Messaging.Abstractions;
using Messaging.Abstractions.Channels;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Notifications.Domain.Repositories;
using Notifications.Infrastructure.Channels;
using Notifications.Infrastructure.Options;
using Notifications.Infrastructure.Repositories;

namespace Notifications.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddNotificationsInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IPersistentNotificationSink, PersistentNotificationSink>();

        // Push channel
        services.Configure<WebPushOptions>(configuration.GetSection("WebPush"));
        services.AddScoped<INotificationChannelStrategy, PushChannelStrategy>();

        return services;
    }
}
