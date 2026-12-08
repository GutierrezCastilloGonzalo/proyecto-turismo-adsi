using Microsoft.Extensions.DependencyInjection;

namespace IdentityLookup.Presentation;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityLookupPresentation(
        this IServiceCollection services
    ) => services;
}
