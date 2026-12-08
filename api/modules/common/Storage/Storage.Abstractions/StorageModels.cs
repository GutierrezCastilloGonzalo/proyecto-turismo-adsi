namespace Storage.Abstractions;

/// <summary>
/// DTO para subir un archivo al almacenamiento.
/// </summary>
public record StorageFileDto(
    byte[] Buffer,
    string Filename,
    string? OriginalName = null,
    string? ContentType = null,
    long? Size = null,
    string? DescriptiveName = null
);

/// <summary>
/// Metadatos de un objeto almacenado.
/// </summary>
public record StorageObjectMetadata(
    string Key,
    long Size,
    string? Etag = null,
    DateTimeOffset? LastModified = null,
    string? ContentType = null,
    string? Url = null,
    string? Path = null,
    Dictionary<string, string>? CustomMetadata = null,
    string? FileId = null
);

/// <summary>
/// Opciones para la subida de archivos.
/// </summary>
public record StorageUploadOptions(
    string? Path = null,
    string? ContentType = null,
    bool IsPublic = false,
    Dictionary<string, string>? Metadata = null,
    int? ExpiresIn = null
);

/// <summary>
/// Resultado de una descarga.
/// </summary>
public record StorageDownloadResult(byte[] Data, StorageObjectMetadata Metadata);
