using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Setup.Domain.Entities;
using Storage.Abstractions;
using Storage.Domain;
using Storage.Domain.Attributes;
using Storage.Domain.Enums;
using Storage.Domain.ValueObjects;

namespace Storage.Infrastructure;

/// <summary>
/// Implementación del servicio de almacenamiento usando Cloudflare R2 (compatible con S3).
/// </summary>
internal class StorageService(IOptions<StorageSettings> settings, ILogger<StorageService> logger)
    : IStorageService
{
    private readonly StorageSettings _settings = settings.Value;

    private AmazonS3Client CreateClient()
    {
        var endpoint = $"https://{_settings.AccountId}.r2.cloudflarestorage.com";

        var config = new AmazonS3Config
        {
            ServiceURL = endpoint,
            AuthenticationRegion = _settings.Region,
            ForcePathStyle = true,
        };

        return new AmazonS3Client(_settings.AccessKeyId, _settings.SecretAccessKey, config);
    }

    public async Task<StorageObjectMetadata> UploadFileAsync(
        StorageFileDto file,
        StorageUploadOptions? options = null,
        CancellationToken cancellationToken = default
    )
    {
        // El tipo sale de los bytes, no de lo declarado: `options.ContentType` y
        // `file.ContentType` son candidatos, y los callers que reciben multipart le pasan
        // acá lo que dijo el cliente. Es el único punto por el que pasa TODA subida.
        //
        // Va FUERA del try a propósito: un contenido que contradice lo declarado es una
        // DomainException (422), y el catch de abajo reenvuelve TODO en
        // InvalidOperationException — que GlobalExceptionHandler mapea a 500. Adentro, el
        // rechazo se le mostraría al usuario como "Error interno".
        var contentType =
            FileContentInspector.ResolveContentType(
                file.Buffer,
                options?.ContentType ?? file.ContentType
            ) ?? "application/octet-stream";

        try
        {
            // La extensión de la key se deriva del tipo YA resuelto: si saliera de lo declarado,
            // un PDF aceptado en una propiedad que admite PDF quedaría guardado como `.jpg`.
            var (key, path, fileId) = GenerateKey(file, options, contentType);

            // Cloudflare R2 / S3 metadata: solo ASCII imprimible, sin tildes/ñ.
            var sanitizedMetadata = SanitizeMetadata(options?.Metadata ?? []);

            using var stream = new MemoryStream(file.Buffer);
            using var client = CreateClient();

            var request = new PutObjectRequest
            {
                BucketName = _settings.BucketName,
                Key = key,
                InputStream = stream,
                ContentType = contentType,
                // Cloudflare R2 no soporta STREAMING-AWS4-HMAC-SHA256-PAYLOAD-TRAILER.
                // Forzamos AWS4-HMAC-SHA256 estándar deshabilitando payload signing.
                DisablePayloadSigning = true,
            };

            // Contenido que el navegador podría ejecutar al navegar a su URL —SVG, y todo lo que
            // el catálogo no conoce, empezando por text/html— se sube inerte. `<img src>` sigue
            // funcionando (ahí el script no corre nunca) y los tipos inertes del catálogo, PDF
            // incluido, se siguen sirviendo inline. Ver ADR-011 del base-backend-template.
            if (FileContentInspector.MustBeServedInert(contentType))
                request.Headers.ContentDisposition = "attachment";

            foreach (var (metaKey, metaValue) in sanitizedMetadata)
                request.Metadata.Add(metaKey, metaValue);

            var result = await client.PutObjectAsync(request, cancellationToken);

            var publicUrl = string.IsNullOrEmpty(_settings.PublicUrl)
                ? null
                : $"{_settings.PublicUrl.TrimEnd('/')}/{key}";

            return new StorageObjectMetadata(
                Key: key,
                Size: file.Buffer.Length,
                Etag: result.ETag?.Replace("\"", "", StringComparison.Ordinal),
                LastModified: DateTimeOffset.UtcNow,
                ContentType: contentType,
                Url: publicUrl,
                Path: path,
                CustomMetadata: options?.Metadata,
                FileId: fileId
            );
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error al subir archivo: {Message}", ex.Message);
            throw new InvalidOperationException($"Error al subir archivo: {ex.Message}", ex);
        }
    }

    public async Task<StorageDownloadResult> DownloadFileAsync(
        string key,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            var normalizedKey = NormalizeKey(key);
            using var client = CreateClient();

            var request = new GetObjectRequest
            {
                BucketName = _settings.BucketName,
                Key = normalizedKey,
            };

            using var response = await client.GetObjectAsync(request, cancellationToken);
            using var memoryStream = new MemoryStream();
            await response.ResponseStream.CopyToAsync(memoryStream, cancellationToken);
            var data = memoryStream.ToArray();

            var metadata = new StorageObjectMetadata(
                Key: normalizedKey,
                Size: response.ContentLength > 0 ? response.ContentLength : data.Length,
                ContentType: response.Headers.ContentType,
                Etag: response.ETag?.Replace("\"", "", StringComparison.Ordinal),
                LastModified: response.LastModified != default
                    ? new DateTimeOffset(response.LastModified, TimeSpan.Zero)
                    : null,
                CustomMetadata: ParseMetadata(response.Metadata)
            );

            return new StorageDownloadResult(data, metadata);
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Error al descargar archivo con clave {Key}: {Message}",
                key,
                ex.Message
            );
            throw new InvalidOperationException($"Error al descargar archivo: {ex.Message}", ex);
        }
    }

    public async Task<bool> DeleteFileAsync(
        string key,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            var normalizedKey = NormalizeKey(key);
            using var client = CreateClient();

            var request = new DeleteObjectRequest
            {
                BucketName = _settings.BucketName,
                Key = normalizedKey,
            };

            await client.DeleteObjectAsync(request, cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Error al eliminar archivo con clave {Key}: {Message}",
                key,
                ex.Message
            );
            return false;
        }
    }

    public async Task<StorageObjectMetadata> GetFileMetadataAsync(
        string key,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            var normalizedKey = NormalizeKey(key);
            using var client = CreateClient();

            var request = new GetObjectMetadataRequest
            {
                BucketName = _settings.BucketName,
                Key = normalizedKey,
            };

            var result = await client.GetObjectMetadataAsync(request, cancellationToken);

            return new StorageObjectMetadata(
                Key: normalizedKey,
                Size: result.ContentLength,
                ContentType: result.Headers.ContentType,
                Etag: result.ETag?.Replace("\"", "", StringComparison.Ordinal),
                LastModified: result.LastModified != default
                    ? new DateTimeOffset(result.LastModified, TimeSpan.Zero)
                    : null,
                CustomMetadata: ParseMetadata(result.Metadata)
            );
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Error al obtener metadatos del archivo con clave {Key}: {Message}",
                key,
                ex.Message
            );
            throw new InvalidOperationException($"Error al obtener metadatos: {ex.Message}", ex);
        }
    }

    public async Task<string> GeneratePresignedUrlAsync(
        string key,
        int expiresInSeconds = 3600,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            var normalizedKey = NormalizeKey(key);
            using var client = CreateClient();

            var request = new GetPreSignedUrlRequest
            {
                BucketName = _settings.BucketName,
                Key = normalizedKey,
                Expires = DateTime.UtcNow.AddSeconds(expiresInSeconds),
                Verb = HttpVerb.GET,
            };

            // GetPreSignedURL es síncrono en AWSSDK.S3
            var url = await Task.FromResult(client.GetPreSignedURL(request));
            return url;
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Error al generar URL prefirmada para {Key}: {Message}",
                key,
                ex.Message
            );
            throw new InvalidOperationException(
                $"Error al generar URL prefirmada: {ex.Message}",
                ex
            );
        }
    }

    public async Task<bool> DeleteIfExistsAsync(
        string? key,
        CancellationToken cancellationToken = default
    )
    {
        if (string.IsNullOrWhiteSpace(key))
            return false;

        return await DeleteFileAsync(key, cancellationToken);
    }

    public async Task<string> ReplaceFileAsync(
        StorageFileDto file,
        StorageUploadOptions options,
        string? previousKey,
        CancellationToken cancellationToken = default
    )
    {
        var meta = await UploadFileAsync(file, options, cancellationToken);
        var newUrl = meta.Url ?? meta.Key;

        if (!string.IsNullOrWhiteSpace(previousKey) && previousKey != newUrl)
            await DeleteFileAsync(previousKey, cancellationToken);

        return newUrl;
    }

    public Task<StoredFile> UploadForEntityAsync<T>(
        T entity,
        string propertyName,
        StorageFileDto file,
        CancellationToken cancellationToken = default
    )
        where T : BaseEntity, IFileStorable =>
        UploadForEntityAsync<T>(entity.Id, propertyName, file, cancellationToken);

    public async Task<StoredFile> UploadForEntityAsync<T>(
        Guid entityId,
        string propertyName,
        StorageFileDto file,
        CancellationToken cancellationToken = default
    )
        where T : IFileStorable
    {
        var config = GetFileConfig<T>(propertyName);
        // Devuelve el tipo REAL (leído de los bytes): es el que se persiste y se sirve, no el
        // que declaró el cliente. El tamaño también se mide sobre el buffer.
        var contentType = config.ValidateContent(file.Buffer, file.ContentType);

        var path = ResolveStoragePath<T>(entityId, config);
        var meta = await UploadFileAsync(
            file with
            {
                ContentType = contentType,
            },
            new StorageUploadOptions(Path: path),
            cancellationToken
        );

        return new StoredFile(
            Url: meta.Url ?? meta.Key,
            FileName: file.OriginalName ?? file.Filename,
            ContentType: contentType,
            Size: file.Buffer.Length,
            UploadedAt: DateTimeOffset.UtcNow
        );
    }

    public async Task<StoredFile> ReplaceForEntityAsync<T>(
        T entity,
        string propertyName,
        StorageFileDto file,
        StoredFile? previous,
        CancellationToken cancellationToken = default
    )
        where T : BaseEntity, IFileStorable
    {
        var stored = await UploadForEntityAsync(entity, propertyName, file, cancellationToken);

        if (previous is not null)
            await DeleteIfExistsAsync(previous.Url, cancellationToken);

        return stored;
    }

    // ─── Overloads type-safe con expression-based selector ──────────────

    public Task<StoredFile> UploadForEntityAsync<T>(
        Guid entityId,
        Expression<Func<T, object?>> propertySelector,
        StorageFileDto file,
        CancellationToken cancellationToken = default
    )
        where T : IFileStorable =>
        UploadForEntityAsync<T>(
            entityId,
            ExtractPropertyName(propertySelector),
            file,
            cancellationToken
        );

    public Task<StoredFile> UploadForEntityAsync<T>(
        T entity,
        Expression<Func<T, object?>> propertySelector,
        StorageFileDto file,
        CancellationToken cancellationToken = default
    )
        where T : BaseEntity, IFileStorable =>
        UploadForEntityAsync<T>(
            entity.Id,
            ExtractPropertyName(propertySelector),
            file,
            cancellationToken
        );

    public async Task<IReadOnlyList<StoredFile>> UploadManyForEntityAsync<T>(
        Guid entityId,
        Expression<Func<T, object?>> propertySelector,
        IReadOnlyList<StorageFileDto> files,
        int existingCount = 0,
        CancellationToken cancellationToken = default
    )
        where T : IFileStorable
    {
        if (files.Count == 0)
            return [];

        var propertyName = ExtractPropertyName(propertySelector);
        var config = GetFileConfig<T>(propertyName);

        // Fail-fast: validar cantidad total (existentes + nuevos) y TODOS los
        // archivos antes de subir cualquiera (evita estado parcial).
        config.ValidateCount(existingCount + files.Count);
        var verified = files
            .Select(file =>
                file with
                {
                    ContentType = config.ValidateContent(file.Buffer, file.ContentType),
                }
            )
            .ToList();

        var path = ResolveStoragePath<T>(entityId, config);
        var stored = new List<StoredFile>(verified.Count);
        foreach (var file in verified)
        {
            var meta = await UploadFileAsync(
                file,
                new StorageUploadOptions(Path: path),
                cancellationToken
            );
            stored.Add(
                new StoredFile(
                    Url: meta.Url ?? meta.Key,
                    FileName: file.OriginalName ?? file.Filename,
                    ContentType: file.ContentType,
                    Size: file.Buffer.Length,
                    UploadedAt: DateTimeOffset.UtcNow
                )
            );
        }
        return stored;
    }

    public Task<bool> DeleteForEntityAsync<T>(
        Expression<Func<T, object?>> propertySelector,
        StoredFile stored,
        CancellationToken cancellationToken = default
    )
        where T : IFileStorable
    {
        // Resolver el property name dispara una vez la reflexión y valida que el
        // selector apunte a una propiedad real con [FileConfig]. No usamos la
        // config para deletes, pero el chequeo previene typos en código nuevo.
        _ = GetFileConfig<T>(ExtractPropertyName(propertySelector));
        return DeleteIfExistsAsync(stored.Url, cancellationToken);
    }

    // ─── Helpers privados ────────────────────────────────────────────

    private static string ExtractPropertyName<T>(Expression<Func<T, object?>> selector)
    {
        // Soporta dos formas: `x => x.Prop` (member access directo) y
        // `x => (object)x.Prop` (con conversión implícita para value types).
        return selector.Body switch
        {
            MemberExpression m => m.Member.Name,
            UnaryExpression { Operand: MemberExpression m } => m.Member.Name,
            _ => throw new ArgumentException(
                $"Selector debe apuntar a una propiedad directa de {typeof(T).Name}. "
                    + "Ejemplo válido: `x => x.MyProperty`.",
                nameof(selector)
            ),
        };
    }

    private static FileConfigAttribute GetFileConfig<T>(string propertyName)
        where T : IFileStorable
    {
        var prop =
            typeof(T).GetProperty(propertyName)
            ?? throw new InvalidOperationException(
                $"Property '{propertyName}' not found on {typeof(T).Name}."
            );

        return prop.GetCustomAttribute<FileConfigAttribute>()
            ?? throw new InvalidOperationException(
                $"Property '{propertyName}' on {typeof(T).Name} has no [FileConfig] attribute."
            );
    }

    private static string ResolveStoragePath<T>(Guid entityId, FileConfigAttribute config)
        where T : IFileStorable
    {
        // StorageBasePath = ruta más superficial (puede o no contener {id}).
        // [FileConfig].PathSuffix = ruta relativa dentro del base (puede contener {id}
        // o segmentos propios). El placeholder {id} se sustituye sobre la ruta COMPLETA,
        // no solo el base — así el id puede ir en el base (si es lo más superficial) o
        // en la parte relativa. 100% retrocompatible con los paths actuales.
        var combined = string.IsNullOrEmpty(config.PathSuffix)
            ? T.StorageBasePath
            : $"{T.StorageBasePath.TrimEnd('/')}/{config.PathSuffix.Trim('/')}";

        return combined.Replace("{id}", entityId.ToString(), StringComparison.Ordinal).Trim('/');
    }

    private string NormalizeKey(string keyOrUrl)
    {
        if (string.IsNullOrWhiteSpace(keyOrUrl))
            return keyOrUrl;

        if (!Uri.TryCreate(keyOrUrl, UriKind.Absolute, out var uri))
            return keyOrUrl.TrimStart('/');

        if (
            !string.IsNullOrWhiteSpace(_settings.PublicUrl)
            && Uri.TryCreate(_settings.PublicUrl, UriKind.Absolute, out var publicBaseUri)
            && string.Equals(uri.Host, publicBaseUri.Host, StringComparison.OrdinalIgnoreCase)
        )
        {
            var absolutePath = uri.AbsolutePath.TrimStart('/');
            var publicBasePath = publicBaseUri.AbsolutePath.Trim('/');

            if (string.IsNullOrEmpty(publicBasePath))
                return absolutePath;

            var prefix = $"{publicBasePath}/";
            if (absolutePath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return absolutePath[prefix.Length..];

            if (string.Equals(absolutePath, publicBasePath, StringComparison.OrdinalIgnoreCase))
                return string.Empty;

            return absolutePath;
        }

        return uri.AbsolutePath.TrimStart('/');
    }

    /// <summary>
    /// Genera la clave del objeto en el bucket: <c>{basePath}/{uuid}.{ext}</c>.
    /// El <paramref name="options.Path"/> es la fuente de verdad — si no se provee,
    /// se cae a un path genérico <c>uploads/{yyyy}/{MM}/{dd}</c>.
    /// </summary>
    /// <summary>
    /// Compone la key del objeto. <paramref name="effectiveContentType"/> es el tipo YA resuelto
    /// desde los bytes (ADR-011 del base-backend-template), no el declarado: es el que fija la extensión.
    /// </summary>
    internal static (string Key, string Path, string FileId) GenerateKey(
        StorageFileDto file,
        StorageUploadOptions? options,
        string effectiveContentType
    )
    {
        var fileId = Guid.NewGuid().ToString();

        var extension =
            FileContentTypeExtensions.ExtensionFromMimeType(effectiveContentType)
            ?? file.OriginalName?.Split('.').LastOrDefault()
            ?? "";

        var filename = string.IsNullOrEmpty(extension) ? fileId : $"{fileId}.{extension}";

        string basePath;
        if (!string.IsNullOrEmpty(options?.Path))
        {
            basePath = options.Path;
        }
        else
        {
            var now = DateTime.UtcNow;
            var year = now.Year;
            var month = now.Month.ToString("D2", CultureInfo.InvariantCulture);
            var day = now.Day.ToString("D2", CultureInfo.InvariantCulture);
            basePath = $"uploads/{year}/{month}/{day}";
        }

        return ($"{basePath}/{filename}", basePath, fileId);
    }

    private static Dictionary<string, string>? ParseMetadata(MetadataCollection? metadata)
    {
        if (metadata is null || metadata.Count == 0)
            return null;

        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var key in metadata.Keys)
        {
            var normalizedKey = key.ToLowerInvariant()
                .Replace("x-amz-meta-", "", StringComparison.OrdinalIgnoreCase);
            result[normalizedKey] = metadata[key];
        }

        return result;
    }

    private static Dictionary<string, string> SanitizeMetadata(Dictionary<string, string> metadata)
    {
        var sanitized = new Dictionary<string, string>();

        foreach (var (key, value) in metadata)
        {
            var normalized = value.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (var c in normalized)
            {
                if (c is >= ' ' and <= '~')
                    sb.Append(c);
            }

            var sanitizedValue = sb.ToString().Trim();
            if (!string.IsNullOrEmpty(sanitizedValue))
                sanitized[key] = sanitizedValue;
        }

        return sanitized;
    }
}
