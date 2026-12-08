using Setup.Domain.Attributes;

namespace Storage.Domain.ApiSchemas;

/// <summary>
/// Catálogo de tipos de contenido soportados: mapea cada MIME type a su extensión canónica y al
/// nombre del miembro de <c>FileContentType</c>.
///
/// <para>
/// El frontend lo usa para derivar labels cortos —"JPG", "PDF"— sin hardcodear la tabla en TS. Si
/// el back suma un MIME, alcanza con regenerar <c>static-data.json</c>.
/// </para>
/// </summary>
[OpenApiExtraSchema]
public sealed class FileContentTypesCatalog
{
    /// <summary>Diccionario indexado por MIME type.</summary>
    public required Dictionary<string, FileContentTypeDescriptor> Entries { get; init; } = [];
}

/// <summary>
/// Descripción de un MIME type: extensión canónica y nombre del miembro del enum.
/// </summary>
public sealed class FileContentTypeDescriptor
{
    /// <summary>Extensión típica, sin punto. Ej. <c>"jpg"</c>, <c>"pdf"</c>.</summary>
    public required string Extension { get; init; }

    /// <summary>Nombre del miembro de <c>FileContentType</c>. Ej. <c>"ImageJpeg"</c>.</summary>
    public required string EnumName { get; init; }
}
