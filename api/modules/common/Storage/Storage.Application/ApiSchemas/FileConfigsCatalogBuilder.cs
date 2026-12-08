using System.Reflection;
using Setup.Application.Discovery;
using Setup.Domain.Attributes;
using Storage.Domain.ApiSchemas;
using Storage.Domain.Attributes;

namespace Storage.Application.ApiSchemas;

/// <summary>
/// Arma el catálogo recorriendo por reflexión las propiedades decoradas con
/// <see cref="FileConfigAttribute"/> en <see cref="ApplicationAssemblies.All"/>.
///
/// <para>
/// Escanear en vez de registrar a mano es lo que hace que el catálogo no se desincronice: sumar
/// un <c>[FileConfig]</c> en cualquier módulo lo pone en el catálogo sin tocar este archivo. Un
/// registro manual sería una segunda lista que mantener, y las dos listas divergen.
/// </para>
///
/// <para>
/// El template tiene además <c>IFileConfigContribution</c>, para archivos que una operación recibe
/// y descarta sin colgar de ninguna entidad —una importación por Excel—. Acá no hay ningún caso
/// así, y se deja afuera hasta que lo haya.
/// </para>
/// </summary>
[StaticOpenApiData]
public static class FileConfigsCatalogBuilder
{
    public static FileConfigsCatalog Build()
    {
        var configs = new Dictionary<string, FileConfigDescriptor>(StringComparer.Ordinal);

        foreach (var assembly in ApplicationAssemblies.All)
        {
            foreach (var type in GetExportedTypesSafe(assembly))
            {
                foreach (
                    var prop in type.GetProperties(
                        BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly
                    )
                )
                {
                    var attr = prop.GetCustomAttribute<FileConfigAttribute>();
                    if (attr is null)
                        continue;

                    configs[$"{type.Name}.{prop.Name}"] = new FileConfigDescriptor
                    {
                        MaxSizeBytes = attr.MaxSizeBytes,
                        AcceptedMimeTypes = attr.ResolveAcceptedMimeTypes(),
                        // Sentinela 0 → null: el frontend lee "sin tope" como ausencia del dato,
                        // no como cero, que ahí significaría "no se admite ninguno".
                        MaxCount = attr.MaxCount > 0 ? attr.MaxCount : null,
                        PathSuffix = attr.PathSuffix,
                    };
                }
            }
        }

        return new FileConfigsCatalog { Configs = configs };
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
