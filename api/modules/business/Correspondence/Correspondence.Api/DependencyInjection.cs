using Microsoft.Extensions.DependencyInjection;

namespace Correspondence.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddCorrespondencePresentation(
        this IServiceCollection services
    ) => services;
}
