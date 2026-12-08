using Microsoft.Extensions.DependencyInjection;

namespace EmailDelivery.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddEmailDeliveryPresentation(
        this IServiceCollection services
    ) => services;
}
