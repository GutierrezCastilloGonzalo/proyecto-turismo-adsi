using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Storage.Abstractions;
using Storage.Infrastructure.Interceptors;

namespace Storage.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddStorageInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services
            .AddOptions<StorageSettings>()
            .Bind(configuration.GetSection(StorageSettings.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddScoped<IStorageService, StorageService>();
        services.AddScoped<OrphanedFileCleanupInterceptor>();

        return services;
    }
}
