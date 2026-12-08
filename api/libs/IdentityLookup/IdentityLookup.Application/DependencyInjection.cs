using System.Reflection;
using FluentValidation;
using IdentityLookup.Application.Contracts;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace IdentityLookup.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityLookupApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();
        services.AddValidatorsFromAssembly(assembly);
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));
        services.AddScoped<IIdentityLookup, IdentityLookupService>();
        return services;
    }
}
