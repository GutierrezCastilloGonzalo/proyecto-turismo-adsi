using System.Reflection;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Setup.Domain.Attributes;

namespace TourismHub.Api.OpenApi;

/// <summary>
/// Descubre tipos decorados con <see cref="OpenApiExtraSchemaAttribute"/> en las assemblies
/// provistas y los registra en <c>components.schemas</c>.
///
/// <para>
/// Equivalente al <c>@ApiExtraModels()</c> de NestJS — permite exponer tipos que ningún endpoint
/// retorna directamente, como <see cref="Storage.Domain.Enums.FileContentType"/>: el catálogo de
/// tipos de archivo aceptados vive en el back, y sin esto el front no tiene de dónde leerlo y
/// termina repitiendo la lista a mano.
/// </para>
/// </summary>
public class ExtraSchemasDocumentTransformer(IEnumerable<Assembly> assemblies)
    : IOpenApiDocumentTransformer
{
    public async Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken
    )
    {
        var extraTypes = assemblies
            .Distinct()
            .SelectMany(GetExportedTypesSafe)
            .Where(t =>
                ((t.IsClass && !t.IsAbstract) || t.IsEnum)
                && t.GetCustomAttribute<OpenApiExtraSchemaAttribute>(inherit: false) is not null
            )
            .ToList();

        if (extraTypes.Count == 0)
            return;

        document.Components ??= new OpenApiComponents();
        document.Components.Schemas ??= new Dictionary<string, IOpenApiSchema>();

        foreach (var type in extraTypes)
        {
            // GetOrCreateSchemaAsync materializa el schema desde el tipo CLR respetando los schema
            // transformers ya registrados (el de enums a string, sin ir más lejos) — el resultado
            // coincide con el que se hubiera generado si un endpoint lo declarara.
            var schema = await context.GetOrCreateSchemaAsync(type, null, cancellationToken);
            document.Components.Schemas[type.Name] = schema;
        }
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
    }
}
