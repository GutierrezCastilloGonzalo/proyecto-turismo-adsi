using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pricing.Application.ExchangeRates.Sync;
using Pricing.Domain.Repositories;
using Pricing.Infrastructure.ExchangeRates.Sync;
using Pricing.Infrastructure.Repositories;

namespace Pricing.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPricingInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services
            .AddOptions<ExchangeRateApiSettings>()
            .Bind(configuration.GetSection(ExchangeRateApiSettings.SectionName));

        services.AddScoped<IExchangeRateRepository, ExchangeRateRepository>();
        services.AddScoped<IExchangeRateSyncRunRepository, ExchangeRateSyncRunRepository>();

        services.AddScoped<IVariantAttributeRepository, VariantAttributeRepository>();
        services.AddScoped<IVariantAttributeValueRepository, VariantAttributeValueRepository>();
        services.AddScoped<ITourTariffRepository, TourTariffRepository>();
        services.AddScoped<ITourAttributeLineRepository, TourAttributeLineRepository>();
        services.AddScoped<ITourAttributeValueRepository, TourAttributeValueRepository>();
        services.AddScoped<ITourVariantRepository, TourVariantRepository>();
        services.AddScoped<ITourVariantValueRepository, TourVariantValueRepository>();
        services.AddScoped<IVariantPriceTierRepository, VariantPriceTierRepository>();

        services.AddScoped<
            Setup.Application.Seeders.IStartupSeeder,
            Seeders.VariantAttributeCatalogSeeder
        >();

        // Tres fuentes, cada una declara qué pares cubre vía Supports(); el handler de sync
        // recorre IEnumerable<IExchangeRateSource> y usa la primera que aplique. BCRP primero:
        // es la única con compra/venta real para USD/PEN, las otras dan una tasa mid-market.
        services.AddHttpClient<BcrpExchangeRateSource>(
            "Pricing.ExchangeRateSource.Bcrp",
            client => client.Timeout = TimeSpan.FromSeconds(20)
        );
        services.AddHttpClient<FrankfurterExchangeRateSource>(
            "Pricing.ExchangeRateSource.Frankfurter",
            client => client.Timeout = TimeSpan.FromSeconds(20)
        );
        services.AddHttpClient<ExchangeRateApiSource>(
            "Pricing.ExchangeRateSource.ExchangeRateApi",
            client => client.Timeout = TimeSpan.FromSeconds(20)
        );
        services.AddScoped<IExchangeRateSource>(sp =>
            sp.GetRequiredService<BcrpExchangeRateSource>()
        );
        services.AddScoped<IExchangeRateSource>(sp =>
            sp.GetRequiredService<FrankfurterExchangeRateSource>()
        );
        services.AddScoped<IExchangeRateSource>(sp =>
            sp.GetRequiredService<ExchangeRateApiSource>()
        );

        return services;
    }
}
