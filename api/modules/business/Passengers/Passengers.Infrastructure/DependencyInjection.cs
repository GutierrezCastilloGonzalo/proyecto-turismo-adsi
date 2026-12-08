using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Passengers.Domain.Repositories;
using Passengers.Infrastructure.Repositories;

namespace Passengers.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPassengersInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        _ = configuration;
        services.AddScoped<IPassengerRepository, PassengerRepository>();
        services.AddScoped<IPassengerDocumentRepository, PassengerDocumentRepository>();
        return services;
    }
}
