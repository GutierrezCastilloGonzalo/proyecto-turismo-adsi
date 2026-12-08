namespace Storage.Domain.ValueObjects;

/// <summary>
/// Value object for a file stored in external storage (e.g. Cloudflare R2).
/// Persisted as jsonb column. Replaces raw string URLs and ad-hoc file VOs.
/// </summary>
public record StoredFile(
    string Url,
    string FileName,
    string? ContentType = null,
    long? Size = null,
    DateTimeOffset? UploadedAt = null
);
