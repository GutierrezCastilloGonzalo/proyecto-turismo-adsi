using Microsoft.Extensions.DependencyInjection;
using Setup.Application.Common;
using Setup.Application.Sync;
using Setup.Domain.Context;
using Setup.Domain.Repositories;
using Setup.Infrastructure.Context;
using Setup.Infrastructure.Interceptors;
using Setup.Infrastructure.Persistence;
using Setup.Infrastructure.PostCommit;
using Setup.Infrastructure.Sync;

namespace Setup.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddSetupInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IPostCommitEventBuffer, InMemoryPostCommitEventBuffer>();
        services.AddScoped<UpdatedAtStampInterceptor>();
        services.AddScoped<UtcDateTimeOffsetInterceptor>();
        services.AddScoped<DomainEventInterceptor>();
        services.AddScoped<PostCommitTransactionInterceptor>();
        services.AddScoped<CurrentUserContext>();
        services.AddScoped<ICurrentUserContext>(sp => sp.GetRequiredService<CurrentUserContext>());
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IDistributedSyncLock, PostgresDistributedSyncLock>();
        return services;
    }
}
