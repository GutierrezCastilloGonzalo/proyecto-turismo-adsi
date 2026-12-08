using System.Linq.Expressions;
using Setup.Domain.Entities;
using Storage.Abstractions;
using Storage.Domain;
using Storage.Domain.ValueObjects;

namespace Catalog.IntegrationTests.TourImages;

/// <summary>
/// Doble en memoria de <see cref="IStorageService"/>. Ninguna prueba sale a la red ni necesita
/// credenciales de R2.
/// <para>
/// Reproduce lo único que a los handlers les importa del servicio real: que
/// <c>UploadForEntityAsync</c> resuelva la ruta desde <c>T.StorageBasePath</c> sustituyendo
/// <c>{id}</c> con el Guid recibido, y devuelva un <see cref="StoredFile"/> con esa URL. Lo demás
/// lanza: si una prueba llega ahí, es que el handler hace algo que nadie diseñó.
/// </para>
/// </summary>
public sealed class FakeStorageService : IStorageService
{
    public const string PublicUrl = "https://cdn.test";

    /// <summary>Las claves subidas, en orden. Sirve para afirmar la ruta del bucket.</summary>
    public List<string> Uploads { get; } = [];

    /// <summary>Las claves borradas, en orden.</summary>
    public List<string> Deleted { get; } = [];

    public Task<StoredFile> UploadForEntityAsync<T>(
        Guid entityId,
        Expression<Func<T, object?>> propertySelector,
        StorageFileDto file,
        CancellationToken cancellationToken = default
    )
        where T : IFileStorable
    {
        var path = T.StorageBasePath.Replace("{id}", entityId.ToString(), StringComparison.Ordinal);
        var key = $"{path}/{Guid.NewGuid():N}";
        Uploads.Add(key);

        return Task.FromResult(
            new StoredFile(
                $"{PublicUrl}/{key}",
                file.OriginalName ?? file.Filename,
                file.ContentType,
                file.Size,
                DateTimeOffset.UtcNow
            )
        );
    }

    public Task<bool> DeleteIfExistsAsync(
        string? key,
        CancellationToken cancellationToken = default
    )
    {
        if (string.IsNullOrWhiteSpace(key))
            return Task.FromResult(false);

        Deleted.Add(key);
        return Task.FromResult(true);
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
        T entity,
        Expression<Func<T, object?>> propertySelector,
        StorageFileDto file,
        CancellationToken cancellationToken = default
    )
        where T : BaseEntity, IFileStorable => throw new NotSupportedException();

    public Task<StoredFile> ReplaceForEntityAsync<T>(
        T entity,
        string propertyName,
        StorageFileDto file,
        StoredFile? previous,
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
