using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using People.Domain.Repositories;
using People.Infrastructure.Interceptors;
using People.Infrastructure.Repositories;

namespace People.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPeopleInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        _ = configuration;
        services.AddScoped<IPersonRepository, PersonRepository>();
        services.AddScoped<PersonChildActiveSyncInterceptor>();
        return services;
    }
}
