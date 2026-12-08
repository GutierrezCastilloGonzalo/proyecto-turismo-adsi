using System.Reflection;
using Auth.Domain.Authorization;

namespace Auth.Application.Authorization;

/// <summary>
/// Descubre <see cref="IPermissionModule"/> + <see cref="IModuleScopedResource"/>.
/// El picker de roles del admin agrupa por este catálogo (no por app del launcher).
/// </summary>
public static class PermissionModulesCatalogBuilder
{
    public static PermissionModulesCatalog Build() => BuildUncached();

    private static PermissionModulesCatalog BuildUncached()
    {
        var modulesById = DiscoverModules();
        var resourcesByModule = DiscoverResourceMemberships();

        var descriptors = modulesById
            .Values.Select(m => new PermissionModuleDescriptor
            {
                Id = m.Id,
                Label = m.Label,
                Description = m.Description,
                Order = m.Order,
                IconKey = m.IconKey,
                RouteKey = m.RouteKey,
                Resources = resourcesByModule.TryGetValue(m.Id, out var resources)
                    ? resources.OrderBy(r => r, StringComparer.Ordinal).ToList()
                    : [],
            })
            .OrderBy(d => d.Order)
            .ThenBy(d => d.Label, StringComparer.Ordinal)
            .ToList();

        return new PermissionModulesCatalog { Modules = descriptors };
    }

    private sealed record ModuleMeta(
        string Id,
        string Label,
        string? Description,
        int Order,
        string? IconKey,
        string? RouteKey
    );

    private static Dictionary<string, ModuleMeta> DiscoverModules()
    {
        var result = new Dictionary<string, ModuleMeta>(StringComparer.Ordinal);
        var contract = typeof(IPermissionModule);

        foreach (var type in EnumerateCandidateTypes())
        {
            if (!contract.IsAssignableFrom(type))
                continue;

            var meta = ReadModuleMeta(type);
            if (meta is null)
                continue;

            result.TryAdd(meta.Id, meta);
        }

        return result;
    }

    private static Dictionary<string, List<string>> DiscoverResourceMemberships()
    {
        var result = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        var resourceContract = typeof(IResourceDefinition);
        var moduleScopedContract = typeof(IModuleScopedResource);

        foreach (var type in EnumerateCandidateTypes())
        {
            if (!resourceContract.IsAssignableFrom(type))
                continue;
            if (!moduleScopedContract.IsAssignableFrom(type))
                continue;

            var resourceName = ReadStaticString(type, nameof(IResourceDefinition.ResourceName));
            var moduleId = ReadStaticString(type, nameof(IModuleScopedResource.Module));
            if (resourceName is null || moduleId is null)
                continue;

            if (!result.TryGetValue(moduleId, out var list))
            {
                list = [];
                result[moduleId] = list;
            }

            list.Add(resourceName);
        }

        return result;
    }

    private static IEnumerable<Type> EnumerateCandidateTypes()
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            if (assembly.IsDynamic)
                continue;

            var name = assembly.GetName().Name;
            if (
                name is null
                || name.StartsWith("System", StringComparison.Ordinal)
                || name.StartsWith("Microsoft", StringComparison.Ordinal)
            )
                continue;

            foreach (var type in GetExportedTypesSafe(assembly))
            {
                if (type is { IsAbstract: false, IsInterface: false })
                    yield return type;
            }
        }
    }

    private static ModuleMeta? ReadModuleMeta(Type type)
    {
        var id = ReadStaticString(type, nameof(IPermissionModule.Id));
        var label = ReadStaticString(type, nameof(IPermissionModule.Label));
        if (id is null || label is null)
            return null;

        return new ModuleMeta(
            Id: id,
            Label: label,
            Description: ReadStaticString(type, nameof(IPermissionModule.Description)),
            Order: ReadStaticInt(type, nameof(IPermissionModule.Order)) ?? 0,
            IconKey: ReadStaticString(type, nameof(IPermissionModule.IconKey)),
            RouteKey: ReadStaticString(type, nameof(IPermissionModule.RouteKey))
        );
    }

    private static string? ReadStaticString(Type type, string propertyName)
    {
        var prop = type.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Static);
        return prop?.GetValue(null) as string;
    }

    private static int? ReadStaticInt(Type type, string propertyName)
    {
        var prop = type.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Static);
        return prop?.GetValue(null) as int?;
    }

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
