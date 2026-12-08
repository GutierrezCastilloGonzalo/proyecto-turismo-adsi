using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Pricing.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddPricingApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();
        services.AddValidatorsFromAssembly(assembly);
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));
        services.AddScoped<
            Shared.Services.ICurrencyConversionService,
            Shared.Services.CurrencyConversionService
        >();
        services.AddScoped<
            Variants.Services.ITourVariantCombinationResolver,
            Variants.Services.TourVariantCombinationResolver
        >();
        services.AddScoped<
            Variants.Services.IVariantPricingService,
            Variants.Services.VariantPricingService
        >();
        services.AddScoped<
            Variants.Services.ITourVariantProvisioner,
            Variants.Services.TourVariantProvisioner
        >();
        return services;
    }
}
