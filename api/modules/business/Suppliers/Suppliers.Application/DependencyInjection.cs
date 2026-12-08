using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Suppliers.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddSuppliersApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();
        services.AddValidatorsFromAssembly(assembly);
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));
        return services;
    }
}
