using System.Reflection;
using Auth.Application.Authorization;
using Auth.Application.Services;
using Microsoft.EntityFrameworkCore;

namespace Billing.IntegrationTests;

/// <summary>
/// Guardrails contra olvidos manuales: el catálogo de permisos y el <c>DbContext</c> se arman
/// a mano, así que un recurso o un módulo nuevo puede quedar fuera en silencio. Estos tests
/// fallan en ese caso en vez de dejar un 403 o un mapeo sin esquema.
/// </summary>
public sealed class CatalogConsistencyTests
{
    /// <summary>
    /// Espeja 1:1 los <c>ApplyConfigurationsFromAssembly</c> de
    /// <c>ApplicationDbContext.OnModelCreating</c>, vía typeof.
    /// Módulo nuevo = agregar línea aquí Y en el DbContext.
    /// </summary>
    private static readonly Assembly[] AppliedConfigurationAssemblies =
    [
        typeof(Auth.Infrastructure.Configuration.AccountConfiguration).Assembly,
        typeof(Setup.Infrastructure.Configuration.OutboxMessageConfiguration).Assembly,
        typeof(EmailDelivery.Infrastructure.Configuration.EmailOutboxMessageConfiguration).Assembly,
        typeof(Notifications.Infrastructure.Configuration.NotificationConfiguration).Assembly,
        typeof(Catalog.Infrastructure.Configuration.CurrencyConfiguration).Assembly,
        typeof(People.Infrastructure.Configuration.PersonConfiguration).Assembly,
        typeof(Suppliers.Infrastructure.Configuration.SupplierCategoryConfiguration).Assembly,
        typeof(Pricing.Infrastructure.Configuration.ExchangeRateConfiguration).Assembly,
        typeof(Sales.Infrastructure.Configuration.CustomerConfiguration).Assembly,
        typeof(Billing.Infrastructure.Configuration.PaymentConfiguration).Assembly,
        typeof(Passengers.Infrastructure.Configuration.PassengerConfiguration).Assembly,
        typeof(IdentityLookup.Infrastructure.DependencyInjection).Assembly,
        typeof(I18n.Infrastructure.Configuration.EntityTranslationConfiguration).Assembly,
        typeof(Operations.Infrastructure.Configuration.IncidentConfiguration).Assembly,
        typeof(Correspondence.Infrastructure.Configuration.MailboxAccountConfiguration).Assembly,
        typeof(Purchases.Infrastructure.Configuration.PurchaseOrderConfiguration).Assembly,
    ];

    [Fact]
    public void All_Reflection_Resources_Exist_In_Manual_Catalog()
    {
        EnsureModuleAssembliesLoaded();

        var reflected = PermissionModulesCatalogBuilder
            .Build()
            .Modules.SelectMany(m => m.Resources)
            .ToHashSet(StringComparer.Ordinal);
        var manual = PermissionsCatalog
            .AllResources.Select(r => r.Resource)
            .ToHashSet(StringComparer.Ordinal);

        var missing = reflected.Where(r => !manual.Contains(r)).OrderBy(r => r).ToList();

        Assert.NotEmpty(reflected);
        Assert.Empty(missing);
    }

    [Fact]
    public void All_Configuration_Assemblies_Are_Applied()
    {
        EnsureModuleAssembliesLoaded();

        var applied = AppliedConfigurationAssemblies.ToHashSet();
        var configured = EnumerateCandidateTypes()
            .Where(ImplementsEntityConfiguration)
            .Select(t => t.Assembly)
            .Distinct()
            .ToList();

        var missing = configured
            .Where(a => !applied.Contains(a))
            .Select(a => a.GetName().Name)
            .OrderBy(n => n)
            .ToList();

        Assert.NotEmpty(configured);
        Assert.Empty(missing);
    }

    private static bool ImplementsEntityConfiguration(Type type) =>
        type is { IsAbstract: false, IsInterface: false }
        && type.GetInterfaces()
            .Any(i =>
                i.IsGenericType
                && i.GetGenericTypeDefinition() == typeof(IEntityTypeConfiguration<>)
            );

    private static IEnumerable<Type> EnumerateCandidateTypes()
    {
        var own = typeof(CatalogConsistencyTests).Assembly;

        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.IsDynamic || assembly == own)
                continue;

            var name = assembly.GetName().Name;
            if (
                name is null
                || name.StartsWith("System", StringComparison.Ordinal)
                || name.StartsWith("Microsoft", StringComparison.Ordinal)
                || name.StartsWith("xunit", StringComparison.OrdinalIgnoreCase)
            )
                continue;

            foreach (var type in GetExportedTypesSafe(assembly))
                yield return type;
        }
    }

    private static void EnsureModuleAssembliesLoaded()
    {
        var loaded = AppDomain
            .CurrentDomain.GetAssemblies()
            .Where(a => a.GetName().Name is not null)
            .Select(a => a.GetName().Name!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var dll in Directory.EnumerateFiles(AppContext.BaseDirectory, "*.dll"))
        {
            var name = Path.GetFileNameWithoutExtension(dll);
            if (!IsModuleAssembly(name) || loaded.Contains(name))
                continue;

            try
            {
                Assembly.LoadFrom(dll);
            }
            catch
            {
                // Best effort: si un dll no carga, la reflexión simplemente no lo ve.
            }
        }
    }

    private static bool IsModuleAssembly(string name) =>
        name.EndsWith(".Domain", StringComparison.Ordinal)
        || name.EndsWith(".Application", StringComparison.Ordinal)
        || name.EndsWith(".Infrastructure", StringComparison.Ordinal)
        || name.StartsWith("TourismHub.", StringComparison.Ordinal);

    private static IEnumerable<Type> GetExportedTypesSafe(Assembly assembly)
    {
        try
        {
            return assembly.GetExportedTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(t => t is not null)!;
        }
        catch
        {
            return [];
        }
    }
}
