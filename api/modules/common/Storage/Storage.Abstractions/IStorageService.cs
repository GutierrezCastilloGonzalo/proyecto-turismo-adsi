using System.Linq.Expressions;
using Setup.Domain.Entities;
using Storage.Domain;
using Storage.Domain.ValueObjects;

namespace Storage.Abstractions;

/// <summary>
/// Puerto principal del servicio de almacenamiento. Concentra tanto las operaciones
/// crudas contra el bucket (upload/download/delete/metadata/presigned) como las
/// helpers de alto nivel que operan sobre entidades <see cref="IFileStorable"/>
/// y resuelven path + validación desde <c>[FileConfig]</c>.
/// </summary>
public interface IStorageService
{
    // ── Operaciones crudas contra el bucket ─────────────────────────

    /// <summary>Sube un archivo al almacenamiento.</summary>
    Task<StorageObjectMetadata> UploadFileAsync(
        StorageFileDto file,
        StorageUploadOptions? options = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>Descarga un archivo del almacenamiento.</summary>
    Task<StorageDownloadResult> DownloadFileAsync(
        string key,
        CancellationToken cancellationToken = default
    );

    /// <summary>Elimina un archivo del almacenamiento.</summary>
    Task<bool> DeleteFileAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Obtiene los metadatos de un archivo sin descargarlo.</summary>
    Task<StorageObjectMetadata> GetFileMetadataAsync(
        string key,
        CancellationToken cancellationToken = default
    );

    /// <summary>Genera una URL prefirmada para acceder a un archivo por tiempo limitado.</summary>
    Task<string> GeneratePresignedUrlAsync(
        string key,
        int expiresInSeconds = 3600,
        CancellationToken cancellationToken = default
    );

    /// <summary>Elimina del bucket si la key no es nula/vacía. Retorna true si se eliminó.</summary>
    Task<bool> DeleteIfExistsAsync(string? key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sube un archivo nuevo y elimina el anterior del bucket si existía.
    /// Retorna la URL (o key) del archivo subido.
    /// </summary>
    Task<string> ReplaceFileAsync(
        StorageFileDto file,
        StorageUploadOptions options,
        string? previousKey,
        CancellationToken cancellationToken = default
    );

    // ── Operaciones entity-aware (IFileStorable + [FileConfig]) ─────

    /// <summary>
    /// Sube un archivo para una entidad <see cref="IFileStorable"/>, lo valida contra
    /// el <c>[FileConfig]</c> declarado en la propiedad, y retorna el <see cref="StoredFile"/>
    /// resultante. El path se resuelve desde <see cref="IFileStorable.StorageBasePath"/>
    /// más el <c>PathSuffix</c> del config (si aplica).
    /// </summary>
    Task<StoredFile> UploadForEntityAsync<T>(
        Guid entityId,
        string propertyName,
        StorageFileDto file,
        CancellationToken cancellationToken = default
    )
        where T : IFileStorable;

    /// <summary>
    /// Conveniencia: misma firma que arriba pero recibiendo la entidad ya cargada.
    /// </summary>
    Task<StoredFile> UploadForEntityAsync<T>(
        T entity,
        string propertyName,
        StorageFileDto file,
        CancellationToken cancellationToken = default
    )
        where T : BaseEntity, IFileStorable;

    /// <summary>
    /// Sube un nuevo archivo para la entidad y elimina del bucket el anterior (si existía).
    /// </summary>
    Task<StoredFile> ReplaceForEntityAsync<T>(
        T entity,
        string propertyName,
        StorageFileDto file,
        StoredFile? previous,
        CancellationToken cancellationToken = default
    )
        where T : BaseEntity, IFileStorable;

    // ── Overloads type-safe con expression-based selector ───────────────
    //
    // Equivalentes a las anteriores pero recibiendo `Expression<Func<T, object?>>`
    // en vez de `string propertyName`. Refactor-friendly: si la propiedad se
    // renombra, el compilador rompe la llamada en vez de fallar en runtime con
    // "Property 'X' not found".

    /// <summary>
    /// Type-safe equivalent of <c>UploadForEntityAsync(entityId, propertyName, ...)</c>.
    /// </summary>
    Task<StoredFile> UploadForEntityAsync<T>(
        Guid entityId,
        Expression<Func<T, object?>> propertySelector,
        StorageFileDto file,
        CancellationToken cancellationToken = default
    )
        where T : IFileStorable;

    /// <summary>
    /// Type-safe equivalent recibiendo la entidad ya cargada.
    /// </summary>
    Task<StoredFile> UploadForEntityAsync<T>(
        T entity,
        Expression<Func<T, object?>> propertySelector,
        StorageFileDto file,
        CancellationToken cancellationToken = default
    )
        where T : BaseEntity, IFileStorable;

    /// <summary>
    /// Sube N archivos a una misma entidad (mismo path). Devuelve los <see cref="StoredFile"/>
    /// en el mismo orden. Útil para entidades con propiedades <c>List&lt;StoredFile&gt;</c>
    /// que aceptan múltiples archivos (ej. <c>Incident.Attachments</c>). Valida cada archivo
    /// individualmente contra el <c>[FileConfig]</c> antes de subir cualquiera (fail-fast).
    /// <para>
    /// Cuando el <c>[FileConfig]</c> declara <c>MaxCount</c>, se valida también el total
    /// (<paramref name="existingCount"/> + <paramref name="files"/>.Count). Para entidades
    /// recién creadas (sin adjuntos previos) basta con omitir el parámetro.
    /// </para>
    /// </summary>
    Task<IReadOnlyList<StoredFile>> UploadManyForEntityAsync<T>(
        Guid entityId,
        Expression<Func<T, object?>> propertySelector,
        IReadOnlyList<StorageFileDto> files,
        int existingCount = 0,
        CancellationToken cancellationToken = default
    )
        where T : IFileStorable;

    /// <summary>
    /// Borra de storage el archivo referenciado por <paramref name="stored"/>.
    /// El <paramref name="propertySelector"/> existe para mantener el contrato
    /// "siempre vinculado a una propiedad <c>[FileConfig]</c>" y permitir futuras
    /// validaciones cruzadas. Si <c>StoredFile.Url</c> es null/vacía, no hace nada.
    /// </summary>
    Task<bool> DeleteForEntityAsync<T>(
        Expression<Func<T, object?>> propertySelector,
        StoredFile stored,
        CancellationToken cancellationToken = default
    )
        where T : IFileStorable;
}
