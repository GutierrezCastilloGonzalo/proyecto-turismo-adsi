using EmailDelivery.Application;
using EmailDelivery.Application.EmailDeliveries;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EmailDelivery.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddEmailDeliveryInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services
            .AddOptions<EmailDeliveryOptions>()
            .Bind(configuration.GetSection(EmailDeliveryOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<
            IValidateOptions<EmailDeliveryOptions>,
            EmailDeliveryOptionsValidator
        >();
        services.AddScoped<IEmailOutbox, EfEmailOutbox>();
        services.AddScoped<IEmailDeliveryRepository, EmailDeliveryRepository>();
        services.AddScoped<IRelatedEmailDeliveryPreviewReader, RelatedEmailDeliveryPreviewReader>();
        services.AddSingleton<EmailOutboxProcessor>();
        services.AddHostedService<EmailDeliveryWorker>();
        return services;
    }
}
