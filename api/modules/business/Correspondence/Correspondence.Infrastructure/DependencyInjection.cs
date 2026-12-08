using Correspondence.Application;
using Correspondence.Domain.Repositories;
using Correspondence.Infrastructure.Directory;
using Correspondence.Infrastructure.Outbox;
using Correspondence.Infrastructure.Providers;
using Correspondence.Infrastructure.Repositories;
using Correspondence.Infrastructure.Security;
using Correspondence.Infrastructure.Workers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Setup.Application.Outbox;

namespace Correspondence.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCorrespondenceInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services
            .AddOptions<CorrespondenceOptions>()
            .Bind(configuration.GetSection(CorrespondenceOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddScoped<IMailboxAccountRepository, MailboxAccountRepository>();
        services.AddScoped<IEmailThreadRepository, EmailThreadRepository>();
        services.AddScoped<IEmailMessageRepository, EmailMessageRepository>();

        services.AddSingleton<IMailboxCredentialProtector, MailboxCredentialProtector>();
        services.AddScoped<GmailMailConnector>();
        services.AddScoped<IMailProviderConnectorFactory, MailProviderConnectorFactory>();
        services.AddScoped<ICustomerDirectory, SalesCustomerDirectory>();

        services.AddScoped<IOutboxMessageHandler, SendCorrespondenceEmailOutboxHandler>();

        services.AddScoped<GmailInboxSyncService>();
        services.AddSingleton<MailboxWatchSignal>();
        services.AddSingleton<IMailboxWatchSignal>(sp =>
            sp.GetRequiredService<MailboxWatchSignal>()
        );
        services.AddHostedService<GmailIdleWatcherService>();

        return services;
    }
}
