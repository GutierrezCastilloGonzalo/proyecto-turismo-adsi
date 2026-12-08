using System.Linq.Expressions;
using System.Reflection;
using Setup.Domain.Entities;
using Storage.Abstractions;
using Storage.Domain;
using Storage.Domain.Attributes;
using Storage.Domain.ValueObjects;

namespace Purchases.IntegrationTests;

/// <summary>
/// Doble en memoria de <see cref="IStorageService"/> para los vouchers (mismo criterio que el de
/// <c>Catalog.IntegrationTests</c>): ninguna prueba sale a la red ni necesita credenciales de R2.
///
/// <para>
/// Reproduce lo que el servicio real hace ANTES de tocar el bucket en
/// <c>ReplaceForEntityAsync</c>: lee el <c>[FileConfig]</c> de la propiedad y valida el contenido
/// con el mismo <see cref="FileConfigAttribute.ValidateContent"/> (tamaño y tipo por la firma de
/// los bytes), arma la ruta con <c>StorageBasePath</c> + <c>PathSuffix</c> y anota el anterior
/// como borrado. Lo demás lanza: si un handler llega ahí, hace algo que nadie diseñó.
/// </para>
/// </summary>
public sealed class FakeStorageService : IStorageService
{
    public const string PublicUrl = "https://cdn.test";

    /// <summary>Las claves subidas, en orden.</summary>
    public List<string> Uploads { get; } = [];

    /// <summary>Las URL borradas por un reemplazo, en orden.</summary>
    public List<string> Deleted { get; } = [];

    public Task<StoredFile> ReplaceForEntityAsync<T>(
        T entity,
        string propertyName,
        StorageFileDto file,
        StoredFile? previous,
        CancellationToken cancellationToken = default
    )
        where T : BaseEntity, IFileStorable
    {
        var config =
            typeof(T).GetProperty(propertyName)?.GetCustomAttribute<FileConfigAttribute>()
            ?? throw new InvalidOperationException(
                $"'{typeof(T).Name}.{propertyName}' no declara [FileConfig]."
            );
        var contentType = config.ValidateContent(file.Buffer, file.ContentType);

        var basePath = T.StorageBasePath.Replace(
            "{id}",
            entity.Id.ToString(),
            StringComparison.Ordinal
        );
        var key = $"{basePath}/{config.PathSuffix}/{Guid.NewGuid():N}-{file.Filename}";
        Uploads.Add(key);
        if (previous is not null)
            Deleted.Add(previous.Url);

        return Task.FromResult(
            new StoredFile(
                $"{PublicUrl}/{key}",
                file.OriginalName ?? file.Filename,
                contentType,
                file.Buffer.Length,
                DateTimeOffset.UtcNow
            )
        );
    }

    // ── Nada más del puerto se usa en estas pruebas ──────────────────

    public Task<StorageObjectMetadata> UploadFileAsync(
        StorageFileDto file,
        StorageUploadOptions? options = null,
        CancellationToken cancellationToken = default
    ) => throw new NotSupportedException();

    public Task<StorageDownloadResult> DownloadFileAsync(
        string key,
        CancellationToken cancellationToken = default
    ) => throw new NotSupportedException();

    public Task<bool> DeleteFileAsync(string key, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public Task<StorageObjectMetadata> GetFileMetadataAsync(
        string key,
        CancellationToken cancellationToken = default
    ) => throw new NotSupportedException();

    public Task<string> GeneratePresignedUrlAsync(
        string key,
        int expiresInSeconds = 3600,
        CancellationToken cancellationToken = default
    ) => throw new NotSupportedException();

    public Task<bool> DeleteIfExistsAsync(
        string? key,
        CancellationToken cancellationToken = default
    ) => throw new NotSupportedException();

    public Task<string> ReplaceFileAsync(
        StorageFileDto file,
        StorageUploadOptions options,
        string? previousKey,
        CancellationToken cancellationToken = default
    ) => throw new NotSupportedException();

    public Task<StoredFile> UploadForEntityAsync<T>(
        Guid entityId,
        string propertyName,
        StorageFileDto file,
        CancellationToken cancellationToken = default
    )
        where T : IFileStorable => throw new NotSupportedException();

    public Task<StoredFile> UploadForEntityAsync<T>(
        T entity,
        string propertyName,
        StorageFileDto file,
        CancellationToken cancellationToken = default
    )
        where T : BaseEntity, IFileStorable => throw new NotSupportedException();

    public Task<StoredFile> UploadForEntityAsync<T>(
        Guid entityId,
        Expression<Func<T, object?>> propertySelector,
        StorageFileDto file,
        CancellationToken cancellationToken = default
    )
        where T : IFileStorable => throw new NotSupportedException();

    public Task<StoredFile> UploadForEntityAsync<T>(
        T entity,
        Expression<Func<T, object?>> propertySelector,
        StorageFileDto file,
        CancellationToken cancellationToken = default
    )
        where T : BaseEntity, IFileStorable => throw new NotSupportedException();

    public Task<IReadOnlyList<StoredFile>> UploadManyForEntityAsync<T>(
        Guid entityId,
        Expression<Func<T, object?>> propertySelector,
        IReadOnlyList<StorageFileDto> files,
        int existingCount = 0,
        CancellationToken cancellationToken = default
    )
        where T : IFileStorable => throw new NotSupportedException();

    public Task<bool> DeleteForEntityAsync<T>(
        Expression<Func<T, object?>> propertySelector,
        StoredFile stored,
        CancellationToken cancellationToken = default
    )
        where T : IFileStorable => throw new NotSupportedException();
}
