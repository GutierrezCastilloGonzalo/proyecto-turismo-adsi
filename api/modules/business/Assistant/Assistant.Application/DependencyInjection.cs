using System.Reflection;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Assistant.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddAssistantApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();
        services.AddValidatorsFromAssembly(assembly);
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));

        // Sin entidades EF nada más referencia Assistant.Domain en runtime y
        // PermissionModulesCatalogBuilder descubre módulos por reflexión sobre
        // AppDomain: se conserva su Assembly porque un discard de typeof() lo
        // elimina el compilador y el módulo caería en "Otros" del picker.
        services.AddSingleton(typeof(Domain.Authorization.AssistantPermissionModule).Assembly);

        return services;
    }
}
