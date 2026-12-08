using Catalog.Application.Currencies.Sync;
using Catalog.Domain.Repositories;
using Catalog.Infrastructure.Currencies.Sync;
using Catalog.Infrastructure.Documents;
using Catalog.Infrastructure.Repositories;
using Catalog.Infrastructure.Seeders;
using Documents.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Setup.Application.Seeders;

namespace Catalog.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCatalogInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        _ = configuration;
        services.AddScoped<ICurrencyRepository, CurrencyRepository>();
        services.AddScoped<ILanguageRepository, LanguageRepository>();
        services.AddScoped<ITourRepository, TourRepository>();
        services.AddScoped<IServiceRepository, ServiceRepository>();
        services.AddScoped<IRecommendationRepository, RecommendationRepository>();
        services.AddScoped<IDestinationRepository, DestinationRepository>();
        services.AddScoped<ITagRepository, TagRepository>();
        services.AddScoped<ITourCategoryRepository, TourCategoryRepository>();
        services.AddScoped<IItineraryRepository, ItineraryRepository>();
        services.AddScoped<ITourImageRepository, TourImageRepository>();
        services.AddScoped<ITourServiceRepository, TourServiceRepository>();
        services.AddScoped<ITourRecommendationRepository, TourRecommendationRepository>();
        services.AddScoped<ITourDestinationLinkRepository, TourDestinationLinkRepository>();
        services.AddScoped<ITourTagLinkRepository, TourTagLinkRepository>();
        services.AddScoped<ITourCategoryLinkRepository, TourCategoryLinkRepository>();
        services.AddScoped<ICurrencyCatalogSyncRunRepository, CurrencyCatalogSyncRunRepository>();
        services.AddHttpClient<ICurrencyCatalogSource, SixIso4217CurrencyCatalogSource>(
            "Catalog.CurrencyCatalogSource",
            client => client.Timeout = TimeSpan.FromSeconds(20)
        );
        services.AddScoped<IStartupSeeder, CurrencyNameI18nBackfillSeeder>();
        services.AddScoped<IStartupSeeder, CurrencyCatalogSeeder>();
        services.AddScoped<IStartupSeeder, LanguageCatalogSeeder>();
        services.AddDocumentRenderer<TourGuidePdfRenderer>();
        return services;
    }
}
