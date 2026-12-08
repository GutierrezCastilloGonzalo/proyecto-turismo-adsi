using Setup.Domain.Attributes;

namespace Storage.Domain.Enums;

/// <summary>
/// MIME content types for file uploads. Centralizes all accepted types
/// so entities use enum values instead of magic strings.
/// Expuesto en <c>components.schemas</c> vía <c>[OpenApiExtraSchema]</c> para
/// que el frontend tenga el catálogo canónico de tipos soportados.
/// </summary>
[OpenApiExtraSchema]
public enum FileContentType
{
    // ── Images ───────────────────────────────────────────────────────
    ImageJpeg,
    ImagePng,
    ImageWebp,
    ImageGif,

    /// <summary>
    /// XML, no imagen binaria: no tiene firma verificable y puede llevar <c>&lt;script&gt;</c>.
    /// Se sube con <c>Content-Disposition: attachment</c> para que sólo sea renderizable como
    /// <c>&lt;img src&gt;</c>, donde el script no corre. Inyectarlo inline en el DOM exige
    /// sanitizarlo, y eso no está implementado — ver ADR-011 del base-backend-template antes de habilitarlo.
    /// </summary>
    ImageSvg,

    // ── Documents ────────────────────────────────────────────────────
    ApplicationPdf,

    // ── Spreadsheets ─────────────────────────────────────────────────
    ApplicationXlsx,
    ApplicationXls,
    ApplicationCsv,

    // ── Office Documents ─────────────────────────────────────────────
    ApplicationDocx,
    ApplicationDoc,
}

/// <summary>
/// Predefined groups of <see cref="FileContentType"/> for common use cases.
/// Use in <see cref="Attributes.FileConfigAttribute"/> as a shorthand
/// instead of listing individual content types.
/// </summary>
public enum ContentTypePreset
{
    /// <summary>No preset — use <see cref="Attributes.FileConfigAttribute.AcceptedContentTypes"/> instead.</summary>
    None,

    /// <summary>JPEG, PNG, WebP</summary>
    Images,

    /// <summary>PDF only</summary>
    Pdf,

    /// <summary>PDF, DOCX, DOC</summary>
    Documents,

    /// <summary>XLSX, XLS, CSV</summary>
    Spreadsheets,

    /// <summary>Images + PDF (common for evidence/scans)</summary>
    ImagesAndPdf,
}

public static class FileContentTypeExtensions
{
    private static readonly Dictionary<FileContentType, (string Mime, string Extension)> Map = new()
    {
        [FileContentType.ImageJpeg] = ("image/jpeg", "jpg"),
        [FileContentType.ImagePng] = ("image/png", "png"),
        [FileContentType.ImageWebp] = ("image/webp", "webp"),
        [FileContentType.ImageGif] = ("image/gif", "gif"),
        [FileContentType.ImageSvg] = ("image/svg+xml", "svg"),
        [FileContentType.ApplicationPdf] = ("application/pdf", "pdf"),
        [FileContentType.ApplicationXlsx] = (
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "xlsx"
        ),
        [FileContentType.ApplicationXls] = ("application/vnd.ms-excel", "xls"),
        [FileContentType.ApplicationCsv] = ("text/csv", "csv"),
        [FileContentType.ApplicationDocx] = (
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            "docx"
        ),
        [FileContentType.ApplicationDoc] = ("application/msword", "doc"),
    };

    private static readonly Dictionary<string, FileContentType> ByMime = Map.ToDictionary(
        kv => kv.Value.Mime,
        kv => kv.Key,
        StringComparer.OrdinalIgnoreCase
    );

    private static readonly Dictionary<ContentTypePreset, FileContentType[]> Presets = new()
    {
        [ContentTypePreset.Images] =
        [
            FileContentType.ImageJpeg,
            FileContentType.ImagePng,
            FileContentType.ImageWebp,
        ],
        [ContentTypePreset.Pdf] = [FileContentType.ApplicationPdf],
        [ContentTypePreset.Documents] =
        [
            FileContentType.ApplicationPdf,
            FileContentType.ApplicationDocx,
            FileContentType.ApplicationDoc,
        ],
        [ContentTypePreset.Spreadsheets] =
        [
            FileContentType.ApplicationXlsx,
            FileContentType.ApplicationXls,
            FileContentType.ApplicationCsv,
        ],
        [ContentTypePreset.ImagesAndPdf] =
        [
            FileContentType.ImageJpeg,
            FileContentType.ImagePng,
            FileContentType.ImageWebp,
            FileContentType.ApplicationPdf,
        ],
    };

    public static string ToMimeType(this FileContentType type) =>
        Map.TryGetValue(type, out var v)
            ? v.Mime
            : throw new ArgumentOutOfRangeException(nameof(type));

    public static string ToExtension(this FileContentType type) =>
        Map.TryGetValue(type, out var v)
            ? v.Extension
            : throw new ArgumentOutOfRangeException(nameof(type));

    public static FileContentType? FromMimeType(string mimeType) =>
        // No usar GetValueOrDefault: para un Dictionary<string, FileContentType> retorna
        // default(FileContentType) (ImageJpeg = 0), no null. TryGetValue es el path correcto.
        ByMime.TryGetValue(mimeType, out var type)
            ? type
            : null;

    /// <summary>Extensión de archivo para un MIME type, o null si no se reconoce.</summary>
    public static string? ExtensionFromMimeType(string mimeType) =>
        FromMimeType(mimeType)?.ToExtension();

    public static FileContentType[] Resolve(this ContentTypePreset preset) =>
        preset == ContentTypePreset.None ? []
        : Presets.TryGetValue(preset, out var types) ? types
        : throw new ArgumentOutOfRangeException(nameof(preset));
}
