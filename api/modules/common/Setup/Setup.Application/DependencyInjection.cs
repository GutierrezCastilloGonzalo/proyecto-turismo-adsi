using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Setup.Application.Behaviors;

namespace Setup.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddSetupApplication(this IServiceCollection services)
    {
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        return services;
    }
}
