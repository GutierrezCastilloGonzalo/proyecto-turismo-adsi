using Billing.Domain.Repositories;
using Billing.Infrastructure.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Billing.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddBillingInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        _ = configuration;
        services.AddScoped<IPaymentHolderRepository, PaymentHolderRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        return services;
    }
}
