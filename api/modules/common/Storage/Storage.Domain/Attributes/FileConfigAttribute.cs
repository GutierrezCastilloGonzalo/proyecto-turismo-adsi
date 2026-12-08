using Setup.Domain.Exceptions;
using Storage.Domain.Enums;

namespace Storage.Domain.Attributes;

/// <summary>
/// Declares file upload constraints on a <see cref="ValueObjects.StoredFile"/> property.
/// Discovered via reflection at startup to expose config to the frontend (SSOT).
/// <para>
/// Use <see cref="Presets"/> for common groups (images, documents) or
/// <see cref="AcceptedContentTypes"/> for individual types. Both lists are merged
/// as a deduplicated set of MIME types — combine freely.
/// </para>
/// <para>
/// For list-valued file properties (e.g. <c>List&lt;StoredFile&gt; Attachments</c>),
/// use <see cref="MaxCount"/> to cap how many files may be associated with the
/// entity. Validation is enforced by <c>IStorageService.UploadManyForEntityAsync</c>.
/// </para>
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class FileConfigAttribute : Attribute
{
    /// <summary>Maximum file size in bytes.</summary>
    public required long MaxSizeBytes { get; init; }

    /// <summary>Individual accepted content types. Merged with <see cref="Presets"/> if both set.</summary>
    public FileContentType[]? AcceptedContentTypes { get; init; }

    /// <summary>
    /// Predefined groups of content types. Merged with <see cref="AcceptedContentTypes"/>
    /// as a deduplicated set (use multiple presets to express e.g. <c>Images + Documents</c>).
    /// </summary>
    public ContentTypePreset[]? Presets { get; init; }

    /// <summary>
    /// Maximum number of files for list-valued properties (<c>List&lt;StoredFile&gt;</c>).
    /// <c>0</c> (default) means unbounded — los atributos C# no aceptan <c>int?</c>
    /// como argumento con nombre, así que se usa <c>0</c> como sentinela. Solo se
    /// aplica en <c>UploadManyForEntityAsync</c>; ignorado para propiedades single-file.
    /// </summary>
    public int MaxCount { get; init; }

    /// <summary>
    /// Relative path (within <see cref="IFileStorable.StorageBasePath"/>) for this file
    /// property — analogous to an action's relative route. May itself contain the
    /// <c>{id}</c> placeholder or deeper segments (substituted over the full composed
    /// path). Required when an entity has multiple file properties, or when the entity
    /// id is not the shallowest scope. E.g. base <c>"org-areas/{id}"</c> + suffix
    /// <c>"signature"</c> → <c>"org-areas/{id}/signature"</c>; or base <c>"incidents"</c>
    /// + suffix <c>"{id}/attachments"</c> → <c>"incidents/{id}/attachments"</c>.
    /// </summary>
    public string? PathSuffix { get; init; }

    /// <summary>
    /// Resolves all accepted MIME types by merging <see cref="Presets"/> and
    /// <see cref="AcceptedContentTypes"/> as a deduplicated set.
    /// </summary>
    public string[] ResolveAcceptedMimeTypes()
    {
        var types = new HashSet<FileContentType>();

        if (Presets is not null)
            foreach (var preset in Presets)
                if (preset != ContentTypePreset.None)
                    foreach (var t in preset.Resolve())
                        types.Add(t);

        if (AcceptedContentTypes is not null)
            foreach (var t in AcceptedContentTypes)
                types.Add(t);

        return [.. types.Select(t => t.ToMimeType())];
    }

    /// <summary>
    /// Valida el archivo contra esta config tomando como verdad <b>sus bytes</b>: resuelve el tipo
    /// real con <see cref="FileContentInspector"/>, lo confronta contra la lista blanca y mide el
    /// tamaño sobre el buffer. Es el punto de entrada que deben usar los llamadores — el
    /// <c>Content-Type</c> y el <c>Size</c> que viajan en el upload los declara el cliente.
    /// </summary>
    /// <param name="content">Contenido completo del archivo.</param>
    /// <param name="declaredContentType">Lo que el cliente afirmó que es.</param>
    /// <returns>El MIME efectivo, para persistir y servir en lugar del declarado.</returns>
    /// <exception cref="DomainException">
    /// Si los bytes contradicen el tipo declarado, si el tipo real no está en la lista blanca, o
    /// si el archivo excede <see cref="MaxSizeBytes"/>.
    /// </exception>
    public string? ValidateContent(ReadOnlySpan<byte> content, string? declaredContentType)
    {
        var effectiveContentType = FileContentInspector.ResolveContentType(
            content,
            declaredContentType
        );

        Validate(effectiveContentType, content.Length);

        return effectiveContentType;
    }

    /// <summary>
    /// Valida tipo y tamaño ya resueltos. Throws <see cref="DomainException"/> on violation.
    /// <para>
    /// No mira el contenido: si tenés los bytes a mano usá <see cref="ValidateContent"/>, que
    /// resuelve el tipo real antes de confrontarlo con la lista blanca.
    /// </para>
    /// </summary>
    public void Validate(string? contentType, long? size)
    {
        if (size > MaxSizeBytes)
            throw new DomainException(
                $"El archivo excede el tamaño máximo permitido de {MaxSizeBytes / (1024 * 1024)} MB."
            );

        // Un `contentType` nulo NO es un pase libre: significa que no se pudo determinar el tipo
        // (ni por firma ni por declaración), y una lista blanca declarada no se satisface con
        // "no sé qué es". Antes se salteaba el chequeo entero y el archivo entraba — el mismo
        // agujero del #74 por la puerta de al lado. Una lista vacía sí es ausencia de
        // restricción: la config no declaró tipos, sólo tope de tamaño.
        var accepted = ResolveAcceptedMimeTypes();
        if (accepted.Length > 0 && (contentType is null || !accepted.Contains(contentType)))
            throw new DomainException(
                $"Tipo de archivo no permitido: {contentType ?? "no se pudo determinar"}. "
                    + $"Aceptados: {string.Join(", ", accepted)}."
            );
    }

    /// <summary>
    /// Validates the resulting count of files for list-valued properties. No-op when
    /// <see cref="MaxCount"/> is <c>0</c> (sin tope). Throws <see cref="DomainException"/> on violation.
    /// </summary>
    /// <param name="totalCount">Total number of files after the operation (existing + new).</param>
    public void ValidateCount(int totalCount)
    {
        if (MaxCount > 0 && totalCount > MaxCount)
            throw new DomainException(
                $"Cantidad de archivos excedida: máximo {MaxCount} permitidos."
            );
    }
}
