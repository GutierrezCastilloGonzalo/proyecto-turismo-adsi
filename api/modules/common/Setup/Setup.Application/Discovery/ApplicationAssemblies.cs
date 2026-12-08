using System.Reflection;
using Microsoft.Extensions.DependencyModel;

namespace Setup.Application.Discovery;

/// <summary>
/// Auto-discovery de assemblies de la aplicación. Permite que registries y
/// transformers que escanean por convención (atributos, marker interfaces)
/// no tengan que recibir manualmente la lista de assemblies módulo por módulo.
///
/// <para>
/// Usa <see cref="DependencyContext.Default"/> para descubrir TODAS las
/// assemblies referenciadas por el host — incluyendo las que aún no fueron
/// cargadas al AppDomain — y las carga via <see cref="Assembly.Load(AssemblyName)"/>.
/// Filtra prefijos de .NET, NuGet packages comunes y 3rd-party.
/// </para>
///
/// <para>
/// El resultado se cachea en una <see cref="Lazy{T}"/> singleton — la primera
/// llamada paga el costo de la enumeración, las siguientes son O(1).
/// </para>
/// </summary>
public static class ApplicationAssemblies
{
    private static readonly Lazy<Assembly[]> _all = new(Discover, isThreadSafe: true);

    /// <summary>Todas las assemblies de la aplicación, filtradas y cargadas.</summary>
    public static Assembly[] All => _all.Value;

    private static readonly string[] ExcludedPrefixes =
    [
        "System.",
        "Microsoft.",
        "mscorlib",
        "netstandard",
        "Amazon.",
        "AWSSDK.",
        "Newtonsoft.",
        "MediatR",
        "FluentValidation",
        "AutoMapper",
        "Mapperly",
        "Serilog",
        "Npgsql",
        "Polly",
        "Azure.",
        "Google.",
        "Scalar.",
        "OpenTelemetry",
        "Pipelines.",
        "Humanizer",
        "ImageMagick",
        "SkiaSharp",
        "xunit",
        "NSubstitute",
        "FluentAssertions",
        "coverlet",
    ];

    private static Assembly[] Discover()
    {
        var context = DependencyContext.Default;
        if (context is null)
            return FallbackToAppDomain();

        var names = context
            .RuntimeLibraries.SelectMany(lib => lib.GetDefaultAssemblyNames(context))
            .Where(name => !IsExcluded(name.Name))
            .DistinctBy(name => name.FullName);

        var loaded = new List<Assembly>();
        foreach (var name in names)
        {
            try
            {
                loaded.Add(Assembly.Load(name));
            }
            catch
            {
                // Assembly no cargable (incompatibilidad de framework, etc.) — ignorar.
            }
        }

        return [.. loaded];
    }

    private static Assembly[] FallbackToAppDomain() =>
        [
            .. AppDomain
                .CurrentDomain.GetAssemblies()
                .Where(a => !a.IsDynamic && !IsExcluded(a.GetName().Name)),
        ];

    private static bool IsExcluded(string? name)
    {
        if (string.IsNullOrEmpty(name))
            return true;

        foreach (var prefix in ExcludedPrefixes)
        {
            if (name.StartsWith(prefix, StringComparison.Ordinal))
                return true;
        }
        return false;
    }
}
