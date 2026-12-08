using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Purchases.Domain.Repositories;
using Purchases.Infrastructure.Repositories;

namespace Purchases.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPurchasesInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        _ = configuration;
        services.AddScoped<IPurchaseOrderRepository, PurchaseOrderRepository>();
        services.AddScoped<ISupplierPaymentRepository, SupplierPaymentRepository>();
        return services;
    }
}
