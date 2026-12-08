using IdentityLookup.Application;
using IdentityLookup.Domain.Repositories;
using IdentityLookup.Domain.Services;
using IdentityLookup.Infrastructure.Persistence;
using IdentityLookup.Infrastructure.Repositories;
using IdentityLookup.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace IdentityLookup.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityLookupInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        _ = configuration;
        services.AddScoped<ISunatContributorCacheRepository, SunatContributorCacheRepository>();
        services.AddScoped<INaturalPersonCacheRepository, NaturalPersonCacheRepository>();
        services.AddScoped<
            ILegalRepresentativeCacheRepository,
            LegalRepresentativeCacheRepository
        >();
        services.AddScoped<ILegalEstablishmentCacheRepository, LegalEstablishmentCacheRepository>();
        services.AddScoped<IIdentityLookupUnitOfWork, EfIdentityLookupUnitOfWork>();
        services.AddSingleton<IdentityLookupUpdatedAtInterceptor>();
        services.TryAddSingleton<IUbigeoCatalog, NullUbigeoCatalog>();

        services
            .AddOptions<ApiPeruSettings>()
            .BindConfiguration(ApiPeruSettings.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services
            .AddHttpClient<IDniLookupService, DniLookupService>("IdentityLookup.DniLookupService")
            .ConfigureHttpClient(c => c.Timeout = TimeSpan.FromSeconds(15));
        services
            .AddHttpClient<IRucLookupService, RucLookupService>("IdentityLookup.RucLookupService")
            .ConfigureHttpClient(c => c.Timeout = TimeSpan.FromSeconds(15));

        return services;
    }
}
