using I18n.Domain.Repositories;
using I18n.Infrastructure.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace I18n.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddI18nInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IEntityTranslationRepository, EntityTranslationRepository>();
        return services;
    }
}
