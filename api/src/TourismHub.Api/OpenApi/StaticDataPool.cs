using System.Reflection;
using Setup.Application.Discovery;
using Setup.Domain.Attributes;

namespace TourismHub.Api.OpenApi;

/// <summary>
/// Pool de datos estáticos que el back le publica al frontend: catálogos cuyos VALORES el
/// frontend necesita conocer y que hoy repetiría a mano —los límites de un <c>[FileConfig]</c>,
/// por ejemplo—.
///
/// <para>
/// Se arma una sola vez invocando el <c>Build()</c> estático de cada clase decorada con
/// <see cref="StaticOpenApiDataAttribute"/>, y se indexa por el nombre del tipo que ese builder
/// devuelve. El frontend lo baja con <c>pnpm generate</c> y lo commitea, así que en runtime no
/// hace ninguna llamada.
/// </para>
///
/// <para>
/// <b>Divergencia con el base-backend-template</b>, donde un <c>IHostedService</c> materializa
/// esto en <c>wwwroot/static-data.json</c> y lo sirve el middleware de archivos estáticos. Acá se
/// sirve desde un endpoint: este host no tiene <c>wwwroot</c> ni <c>UseStaticFiles</c>, y montar
/// los dos para un archivo que sólo consume un script de generación era más superficie que la que
/// el problema pide. El contrato que ve el front —<c>GET /static-data.json</c>— es el mismo.
/// </para>
/// </summary>
public static class StaticDataPool
{
    private static readonly Lazy<IReadOnlyDictionary<string, object>> Pool = new(
        Build,
        isThreadSafe: true
    );

    public static IReadOnlyDictionary<string, object> Value => Pool.Value;

    private static IReadOnlyDictionary<string, object> Build()
    {
        var pool = new Dictionary<string, object>(StringComparer.Ordinal);

        foreach (var builder in DiscoverBuilders())
        {
            var data = InvokeBuild(builder);
            if (data is null)
                continue;

            // La clave es el nombre del tipo RESULTADO, no el del builder: es el mismo nombre con
            // el que el tipo aparece en components.schemas, así que el front puede cruzar el valor
            // con su tipo sin una tabla de equivalencias.
            pool[data.GetType().Name] = data;
        }

        return pool;
    }

    private static IEnumerable<Type> DiscoverBuilders()
    {
        foreach (var assembly in ApplicationAssemblies.All)
        {
            foreach (var type in GetExportedTypesSafe(assembly))
            {
                if (type.GetCustomAttribute<StaticOpenApiDataAttribute>() is not null)
                    yield return type;
            }
        }
    }

    private static object? InvokeBuild(Type builderType)
    {
        var method =
            builderType.GetMethod(
                "Build",
                BindingFlags.Public | BindingFlags.Static,
                Type.EmptyTypes
            )
            ?? throw new InvalidOperationException(
                $"{builderType.FullName} está decorada con [StaticOpenApiData] pero no expone un "
                    + "método público estático Build() sin parámetros."
            );

        return method.Invoke(null, null);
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
