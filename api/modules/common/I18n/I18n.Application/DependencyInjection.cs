using FluentValidation;
using I18n.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace I18n.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddI18nApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly)
        );
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddScoped<IEntityTranslationSync, EntityTranslationSync>();
        return services;
    }
}
