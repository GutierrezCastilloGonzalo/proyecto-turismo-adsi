using Documents.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sales.Domain.Repositories;
using Sales.Infrastructure.Documents;
using Sales.Infrastructure.Repositories;
using Sales.Infrastructure.Seeders;
using Setup.Application.Seeders;

namespace Sales.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddSalesInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        _ = configuration;
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<ISellerRepository, SellerRepository>();
        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<IBookingItemRepository, BookingItemRepository>();
        services.AddScoped<IBookingItemValueRepository, BookingItemValueRepository>();
        services.AddScoped<IBookingItineraryRepository, BookingItineraryRepository>();
        services.AddScoped<IBookingItineraryCostRepository, BookingItineraryCostRepository>();
        services.AddScoped<IBookingServiceRepository, BookingServiceRepository>();
        services.AddScoped<IBookingRecommendationRepository, BookingRecommendationRepository>();
        services.AddScoped<IReversalReasonRepository, ReversalReasonRepository>();
        services.AddScoped<IStartupSeeder, SellerRecordSeeder>();
        services.AddScoped<IStartupSeeder, ReversalReasonSeeder>();
        services.AddDocumentRenderer<BookingItineraryPdfRenderer>();
        return services;
    }
}
