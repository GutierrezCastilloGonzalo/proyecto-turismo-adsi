using Auth.Api.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Auth.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddAuthApi(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddSingleton<
            IAuthorizationPolicyProvider,
            PermissionAuthorizationPolicyProvider
        >();
        services.AddTransient<IAuthorizationHandler, PermissionAuthorizationHandler>();
        return services;
    }
}
