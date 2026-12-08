using Assistant.Application;
using Assistant.Infrastructure;
using Auth.Application.Services;
using Auth.Infrastructure;
using Billing.Application;
using Billing.Infrastructure;
using Catalog.Application;
using Catalog.Infrastructure;
using Correspondence.Application;
using Correspondence.Infrastructure;
using Documents.Infrastructure;
using Documents.Pdf;
using Email.Infrastructure;
using EmailDelivery.Application;
using EmailDelivery.Infrastructure;
using I18n.Application;
using I18n.Infrastructure;
using IdentityLookup.Application;
using IdentityLookup.Infrastructure;
using IdentityLookup.Infrastructure.Persistence;
using Messaging.Infrastructure;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Notifications.Application;
using Notifications.Infrastructure;
using Operations.Application;
using Operations.Infrastructure;
using Passengers.Application;
using Passengers.Infrastructure;
using People.Application;
using People.Application.Services;
using People.Infrastructure;
using People.Infrastructure.Interceptors;
using Pricing.Application;
using Pricing.Infrastructure;
using Purchases.Application;
using Purchases.Infrastructure;
using Realtime.Infrastructure;
using Sales.Application;
using Sales.Application.Abstractions;
using Sales.Infrastructure;
using Setup.Application.Common;
using Setup.Infrastructure;
using Setup.Infrastructure.Interceptors;
using Storage.Application;
using Storage.Infrastructure;
using Storage.Infrastructure.Interceptors;
using Suppliers.Application;
using Suppliers.Infrastructure;
using TourismHub.Infrastructure.Outbox;
using TourismHub.Infrastructure.Persistence;
using TourismHub.Infrastructure.Seeders;
using TourismHub.Infrastructure.Services;

namespace TourismHub.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.AddSetupInfrastructure();
        services.AddAuthInfrastructure(configuration);
        services.AddEmailInfrastructure(configuration);
        services.AddEmailDelivery();
        services.AddEmailDeliveryInfrastructure(configuration);
        services.AddRealtime();
        services.AddMessaging();
        services.AddNotificationsApplication();
        services.AddNotificationsInfrastructure(configuration);
        services.AddCatalogApplication();
        services.AddCatalogInfrastructure(configuration);
        services.AddPricingApplication();
        services.AddPricingInfrastructure(configuration);
        services.AddPeopleApplication();
        services.AddPeopleInfrastructure(configuration);
        services.AddIdentityLookupApplication();
        services.AddIdentityLookupInfrastructure(configuration);
        services.AddSuppliersApplication();
        services.AddSuppliersInfrastructure(configuration);
        services.AddSalesApplication();
        services.AddSalesInfrastructure(configuration);
        services.AddAssistantApplication();
        services.AddAssistantInfrastructure(configuration);
        services.AddPricingApplication();
        services.AddPricingInfrastructure(configuration);
        services.AddBillingApplication();
        services.AddBillingInfrastructure(configuration);
        services.AddPurchasesApplication();
        services.AddPurchasesInfrastructure(configuration);
        services.AddPassengersApplication();
        services.AddPassengersInfrastructure(configuration);
        services.AddI18nApplication();
        services.AddI18nInfrastructure();
        services.AddStorageApplication();
        services.AddStorageInfrastructure(configuration);
        services.AddDocuments(configuration);
        services.AddPdfDocuments();
        services.AddOperationsApplication();
        services.AddOperationsInfrastructure(configuration);
        services.AddCorrespondenceApplication();
        services.AddCorrespondenceInfrastructure(configuration);

        var connectionString =
            configuration.GetConnectionString("DefaultConnection")
            ?? configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException(
                "Connection string 'DefaultConnection' no encontrada."
            );

        services.AddDbContext<ApplicationDbContext>(
            (sp, options) =>
            {
                options.AddInterceptors(
                    sp.GetRequiredService<UpdatedAtStampInterceptor>(),
                    sp.GetRequiredService<UtcDateTimeOffsetInterceptor>(),
                    sp.GetRequiredService<IdentityLookupUpdatedAtInterceptor>(),
                    sp.GetRequiredService<OrphanedFileCleanupInterceptor>(),
                    sp.GetRequiredService<PersonChildActiveSyncInterceptor>(),
                    // Estaba registrado como servicio pero nunca enganchado acá, así que los
                    // eventos de dominio se encolaban y no los publicaba nadie.
                    sp.GetRequiredService<DomainEventInterceptor>()
                );

                options.UseNpgsql(connectionString);
            }
        );

        services.AddScoped<DbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ApplicationDbContext>());

        // Persiste las llaves de Data Protection en Postgres (setup.data_protection_keys).
        // Auth.Infrastructure solo llama a AddDataProtection() sin backing store porque no
        // conoce ApplicationDbContext; esta es la única capa que puede cerrar el círculo.
        // Sin esto, los secretos cifrados (ej. contraseñas de aplicación de Correspondence)
        // se vuelven ilegibles tras un redeploy o al escalar a una segunda instancia.
        services
            .AddDataProtection()
            .PersistKeysToDbContext<ApplicationDbContext>()
            .SetApplicationName("TourismHub");
        services.AddScoped<IPersonRoleUsage, PersonRoleUsage>();
        services.AddScoped<ISellerAccountBinder, SellerAccountBinder>();
        services.AddScoped<IAccountSellerProvisioner, AccountSellerProvisioner>();
        services.AddHttpClient();

        // Outbox
        services
            .AddOptions<OutboxOptions>()
            .Bind(configuration.GetSection(OutboxOptions.SectionName));
        services.AddScoped<OutboxBatchProcessor>();
        services.AddHostedService<OutboxProcessorHostedService>();

        // Seeders
        services.AddScoped<Setup.Application.Seeders.IStartupSeeder, DevSampleTourDataSeeder>();
        services.AddScoped<
            Setup.Application.Seeders.IStartupSeeder,
            DevSampleBookingCatalogSeeder
        >();
        services.AddScoped<Setup.Application.Seeders.IStartupSeeder, DevSampleWorldSeeder>();
        services.AddScoped<Setup.Application.Seeders.IStartupSeeder, DevSampleBookingsSeeder>();
        services.AddHostedService<StartupSeederService>();

        return services;
    }
}
