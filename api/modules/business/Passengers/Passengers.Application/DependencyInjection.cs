using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Passengers.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddPassengersApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();
        services.AddValidatorsFromAssembly(assembly);
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));
        return services;
    }
}
