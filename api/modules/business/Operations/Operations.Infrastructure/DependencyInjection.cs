using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Operations.Domain.Repositories;
using Operations.Infrastructure.Repositories;

namespace Operations.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddOperationsInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        _ = configuration;
        services.AddScoped<IIncidentRepository, IncidentRepository>();
        return services;
    }
}
