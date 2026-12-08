using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Sales.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddSalesApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();
        services.AddValidatorsFromAssembly(assembly);
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));
        services.AddScoped<Bookings.Itineraries.BookingItineraryCloner>();
        services.AddScoped<Bookings.Itineraries.BookingItemCostSynchronizer>();
        services.AddScoped<Bookings.Services.BookingServiceCloner>();
        services.AddScoped<Bookings.Recommendations.BookingRecommendationCloner>();
        services.AddScoped<SaleTextFreezer>();
        services.AddScoped<Bookings.Pricing.BookingPriceExplainer>();
        services.AddScoped<Dashboard.Services.SalesDashboardCurrencyHelper>();
        return services;
    }
}
