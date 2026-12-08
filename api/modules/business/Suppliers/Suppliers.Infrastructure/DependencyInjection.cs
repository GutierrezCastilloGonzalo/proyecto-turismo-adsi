using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Setup.Application.Seeders;
using Suppliers.Application.Lookups;
using Suppliers.Domain.Repositories;
using Suppliers.Infrastructure.Lookups;
using Suppliers.Infrastructure.Repositories;
using Suppliers.Infrastructure.Seeders;

namespace Suppliers.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddSuppliersInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        _ = configuration;
        services.AddScoped<ISupplierCategoryRepository, SupplierCategoryRepository>();
        services.AddScoped<ISupplierRepository, SupplierRepository>();
        services.AddScoped<ISupplierServiceRepository, SupplierServiceRepository>();
        services.AddScoped<IItineraryCostRepository, ItineraryCostRepository>();
        services.AddScoped<ISupplierIdentityLookup, SupplierIdentityLookupAdapter>();
        services.AddScoped<IStartupSeeder, SupplierCategoryCatalogSeeder>();
        return services;
    }
}
