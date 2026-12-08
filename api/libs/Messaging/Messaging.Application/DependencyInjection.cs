using Microsoft.Extensions.DependencyInjection;

namespace Messaging.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registers Messaging.Application services. Currently a no-op — the
    /// generic handler lives in Messaging.Infrastructure (needs Realtime deps).
    /// Kept as extension point for future Application-layer services.
    /// </summary>
    public static IServiceCollection AddMessagingApplication(this IServiceCollection services)
    {
        return services;
    }
}
