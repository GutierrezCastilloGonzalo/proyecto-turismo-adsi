using Setup.Domain.Attributes;

namespace Storage.Domain.ApiSchemas;

/// <summary>
/// Catálogo de configuraciones de archivos, descubierto por reflexión sobre las propiedades
/// decoradas con <c>[FileConfig]</c>.
///
/// <para>
/// Llega al frontend por la combinación de dos mecanismos: <c>[OpenApiExtraSchema]</c> pone el
/// TIPO en <c>components.schemas</c> —de ahí sale el tipo TS— y el pool de
/// <c>/static-data.json</c> lleva los VALORES. Sin los dos, el front tiene la forma o los datos,
/// nunca ambos.
/// </para>
///
/// <para>
/// Las claves tienen la forma <c>"EntityType.Property"</c> (ej. <c>"TourImage.File"</c>) para que
/// el cliente pueda hacer lookup sin conocer la estructura del back.
/// </para>
/// </summary>
[OpenApiExtraSchema]
public sealed class FileConfigsCatalog
{
    public required Dictionary<string, FileConfigDescriptor> Configs { get; init; } = [];
}

/// <summary>
/// Descripción serializable de un <c>[FileConfig]</c>: límites y MIME types aceptados.
/// </summary>
public sealed class FileConfigDescriptor
{
    public required long MaxSizeBytes { get; init; }

    public required IReadOnlyList<string> AcceptedMimeTypes { get; init; }

    /// <summary>
    /// Tope de cantidad. <c>null</c> = sin tope.
    /// <para>
    /// El atributo usa <c>int</c> con sentinela <c>0</c> = sin tope (los atributos de C# no
    /// admiten <c>int?</c>); el builder traduce ese cero al <c>null</c> que consume el frontend.
    /// </para>
    /// </summary>
    public int? MaxCount { get; init; }

    public string? PathSuffix { get; init; }
}
