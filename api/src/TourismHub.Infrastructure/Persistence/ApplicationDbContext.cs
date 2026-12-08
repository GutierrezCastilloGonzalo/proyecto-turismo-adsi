using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Setup.Application.Common;
using Setup.Domain.Outbox;

namespace TourismHub.Infrastructure.Persistence;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options),
        IUnitOfWork,
        IDataProtectionKeyContext
{
    private IDbContextTransaction? _transaction;

    public DbSet<Auth.Domain.Entities.Account> Accounts => Set<Auth.Domain.Entities.Account>();
    public DbSet<Auth.Domain.Entities.AccountPreferences> AccountPreferences =>
        Set<Auth.Domain.Entities.AccountPreferences>();
    public DbSet<Auth.Domain.Entities.Session> Sessions => Set<Auth.Domain.Entities.Session>();
    public DbSet<Auth.Domain.Entities.AppRole> Roles => Set<Auth.Domain.Entities.AppRole>();
    public DbSet<Auth.Domain.Entities.RolePermission> RolePermissions =>
        Set<Auth.Domain.Entities.RolePermission>();
    public DbSet<Auth.Domain.Entities.AccountRole> AccountRoles =>
        Set<Auth.Domain.Entities.AccountRole>();
    public DbSet<Auth.Domain.Entities.ApiToken> ApiTokens => Set<Auth.Domain.Entities.ApiToken>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<EmailDelivery.Domain.Entities.EmailOutboxMessage> EmailOutboxMessages =>
        Set<EmailDelivery.Domain.Entities.EmailOutboxMessage>();
    public DbSet<Notifications.Domain.Entities.Notification> Notifications =>
        Set<Notifications.Domain.Entities.Notification>();
    public DbSet<Notifications.Domain.Entities.PushSubscription> PushSubscriptions =>
        Set<Notifications.Domain.Entities.PushSubscription>();
    public DbSet<Catalog.Domain.Entities.Currency> Currencies =>
        Set<Catalog.Domain.Entities.Currency>();
    public DbSet<Catalog.Domain.Entities.Language> Languages =>
        Set<Catalog.Domain.Entities.Language>();
    public DbSet<Catalog.Domain.Entities.Tour> Tours => Set<Catalog.Domain.Entities.Tour>();
    public DbSet<Catalog.Domain.Entities.Service> Services =>
        Set<Catalog.Domain.Entities.Service>();
    public DbSet<Catalog.Domain.Entities.Recommendation> Recommendations =>
        Set<Catalog.Domain.Entities.Recommendation>();
    public DbSet<Catalog.Domain.Entities.Itinerary> Itineraries =>
        Set<Catalog.Domain.Entities.Itinerary>();
    public DbSet<Catalog.Domain.Entities.TourService> TourServices =>
        Set<Catalog.Domain.Entities.TourService>();
    public DbSet<Catalog.Domain.Entities.TourRecommendation> TourRecommendations =>
        Set<Catalog.Domain.Entities.TourRecommendation>();
    public DbSet<Catalog.Domain.Entities.TourImage> TourImages =>
        Set<Catalog.Domain.Entities.TourImage>();
    public DbSet<Catalog.Domain.Entities.TourImageItinerary> TourImageItineraries =>
        Set<Catalog.Domain.Entities.TourImageItinerary>();
    public DbSet<Suppliers.Domain.Entities.SupplierCategory> SupplierCategories =>
        Set<Suppliers.Domain.Entities.SupplierCategory>();
    public DbSet<Suppliers.Domain.Entities.Supplier> Suppliers =>
        Set<Suppliers.Domain.Entities.Supplier>();
    public DbSet<Suppliers.Domain.Entities.SupplierService> SupplierServices =>
        Set<Suppliers.Domain.Entities.SupplierService>();
    public DbSet<Suppliers.Domain.Entities.ItineraryCost> ItineraryCosts =>
        Set<Suppliers.Domain.Entities.ItineraryCost>();
    public DbSet<People.Domain.Entities.Person> People => Set<People.Domain.Entities.Person>();
    public DbSet<Pricing.Domain.Entities.ExchangeRate> ExchangeRates =>
        Set<Pricing.Domain.Entities.ExchangeRate>();
    public DbSet<Sales.Domain.Entities.Customer> Customers => Set<Sales.Domain.Entities.Customer>();
    public DbSet<Sales.Domain.Entities.Seller> Sellers => Set<Sales.Domain.Entities.Seller>();
    public DbSet<Sales.Domain.Entities.BookingItemValue> BookingItemValues =>
        Set<Sales.Domain.Entities.BookingItemValue>();
    public DbSet<Sales.Domain.Entities.BookingService> BookingServices =>
        Set<Sales.Domain.Entities.BookingService>();
    public DbSet<Sales.Domain.Entities.BookingRecommendation> BookingRecommendations =>
        Set<Sales.Domain.Entities.BookingRecommendation>();
    public DbSet<Pricing.Domain.Entities.TourTariff> TourTariffs =>
        Set<Pricing.Domain.Entities.TourTariff>();
    public DbSet<Pricing.Domain.Entities.VariantAttribute> VariantAttributes =>
        Set<Pricing.Domain.Entities.VariantAttribute>();
    public DbSet<Pricing.Domain.Entities.VariantAttributeValue> VariantAttributeValues =>
        Set<Pricing.Domain.Entities.VariantAttributeValue>();
    public DbSet<Pricing.Domain.Entities.TourAttributeLine> TourAttributeLines =>
        Set<Pricing.Domain.Entities.TourAttributeLine>();
    public DbSet<Pricing.Domain.Entities.TourAttributeValue> TourAttributeValues =>
        Set<Pricing.Domain.Entities.TourAttributeValue>();
    public DbSet<Pricing.Domain.Entities.TourVariant> TourVariants =>
        Set<Pricing.Domain.Entities.TourVariant>();
    public DbSet<Pricing.Domain.Entities.TourVariantValue> TourVariantValues =>
        Set<Pricing.Domain.Entities.TourVariantValue>();
    public DbSet<Pricing.Domain.Entities.VariantPriceTier> VariantPriceTiers =>
        Set<Pricing.Domain.Entities.VariantPriceTier>();
    public DbSet<Billing.Domain.Entities.PaymentHolder> PaymentHolders =>
        Set<Billing.Domain.Entities.PaymentHolder>();
    public DbSet<Billing.Domain.Entities.Payment> Payments =>
        Set<Billing.Domain.Entities.Payment>();
    public DbSet<Purchases.Domain.Entities.PurchaseOrder> PurchaseOrders =>
        Set<Purchases.Domain.Entities.PurchaseOrder>();
    public DbSet<Purchases.Domain.Entities.PurchaseOrderLine> PurchaseOrderLines =>
        Set<Purchases.Domain.Entities.PurchaseOrderLine>();
    public DbSet<Purchases.Domain.Entities.SupplierPayment> SupplierPayments =>
        Set<Purchases.Domain.Entities.SupplierPayment>();
    public DbSet<I18n.Domain.Entities.EntityTranslation> EntityTranslations =>
        Set<I18n.Domain.Entities.EntityTranslation>();
    public DbSet<Correspondence.Domain.Entities.MailboxAccount> MailboxAccounts =>
        Set<Correspondence.Domain.Entities.MailboxAccount>();
    public DbSet<Correspondence.Domain.Entities.EmailThread> EmailThreads =>
        Set<Correspondence.Domain.Entities.EmailThread>();
    public DbSet<Correspondence.Domain.Entities.EmailMessage> EmailMessages =>
        Set<Correspondence.Domain.Entities.EmailMessage>();
    public DbSet<Correspondence.Domain.Entities.EmailAttachment> EmailAttachments =>
        Set<Correspondence.Domain.Entities.EmailAttachment>();

    /// <summary>Llaves de Data Protection (cifrado reversible de secretos como la contraseña
    /// de aplicación de Correspondence). Deben persistirse aquí — no en el keyring por defecto
    /// del proceso — o el cifrado se vuelve ilegible tras un redeploy o una segunda instancia.</summary>
    public DbSet<Microsoft.AspNetCore.DataProtection.EntityFrameworkCore.DataProtectionKey> DataProtectionKeys =>
        Set<Microsoft.AspNetCore.DataProtection.EntityFrameworkCore.DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Módulo nuevo = agregar línea aquí (ApplyConfigurationsFromAssembly de su Infrastructure).
        // El guard CatalogConsistencyTests falla si un assembly con *Configuration.cs no está listado.
        builder.Entity<Microsoft.AspNetCore.DataProtection.EntityFrameworkCore.DataProtectionKey>(
            e => e.ToTable("data_protection_keys", "setup")
        );

        builder.ApplyConfigurationsFromAssembly(
            typeof(Auth.Infrastructure.Configuration.AccountConfiguration).Assembly
        );

        builder.ApplyConfigurationsFromAssembly(
            typeof(Setup.Infrastructure.Configuration.OutboxMessageConfiguration).Assembly
        );

        builder.ApplyConfigurationsFromAssembly(
            typeof(EmailDelivery.Infrastructure.Configuration.EmailOutboxMessageConfiguration).Assembly
        );

        builder.ApplyConfigurationsFromAssembly(
            typeof(Notifications.Infrastructure.Configuration.NotificationConfiguration).Assembly
        );

        builder.ApplyConfigurationsFromAssembly(
            typeof(Catalog.Infrastructure.Configuration.CurrencyConfiguration).Assembly
        );

        builder.ApplyConfigurationsFromAssembly(
            typeof(People.Infrastructure.Configuration.PersonConfiguration).Assembly
        );

        builder.ApplyConfigurationsFromAssembly(
            typeof(Suppliers.Infrastructure.Configuration.SupplierCategoryConfiguration).Assembly
        );

        builder.ApplyConfigurationsFromAssembly(
            typeof(Pricing.Infrastructure.Configuration.ExchangeRateConfiguration).Assembly
        );

        builder.ApplyConfigurationsFromAssembly(
            typeof(Sales.Infrastructure.Configuration.CustomerConfiguration).Assembly
        );

        builder.ApplyConfigurationsFromAssembly(
            typeof(Billing.Infrastructure.Configuration.PaymentConfiguration).Assembly
        );

        builder.ApplyConfigurationsFromAssembly(
            typeof(Passengers.Infrastructure.Configuration.PassengerConfiguration).Assembly
        );

        builder.ApplyConfigurationsFromAssembly(
            typeof(IdentityLookup.Infrastructure.DependencyInjection).Assembly
        );

        builder.ApplyConfigurationsFromAssembly(
            typeof(I18n.Infrastructure.Configuration.EntityTranslationConfiguration).Assembly
        );

        builder.ApplyConfigurationsFromAssembly(
            typeof(Operations.Infrastructure.Configuration.IncidentConfiguration).Assembly
        );

        builder.ApplyConfigurationsFromAssembly(
            typeof(Correspondence.Infrastructure.Configuration.MailboxAccountConfiguration).Assembly
        );

        builder.ApplyConfigurationsFromAssembly(
            typeof(Purchases.Infrastructure.Configuration.PurchaseOrderConfiguration).Assembly
        );
    }

    IQueryable<T> IUnitOfWork.Query<T>() => Set<T>();

    void IUnitOfWork.Add<T>(T entity)
        where T : class => Set<T>().Add(entity);

    void IUnitOfWork.Remove<T>(T entity)
        where T : class => Set<T>().Remove(entity);

    public async Task BeginTransactionAsync(CancellationToken ct = default)
    {
        if (Database.ProviderName?.Contains("InMemory", StringComparison.OrdinalIgnoreCase) == true)
            return;

        _transaction ??= await Database.BeginTransactionAsync(ct);
    }

    public async Task CommitTransactionAsync(CancellationToken ct = default)
    {
        if (_transaction is null)
            return;

        await _transaction.CommitAsync(ct);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public async Task RollbackTransactionAsync(CancellationToken ct = default)
    {
        if (_transaction is null)
            return;

        await _transaction.RollbackAsync(ct);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public bool IsInTransaction => _transaction is not null;
}
