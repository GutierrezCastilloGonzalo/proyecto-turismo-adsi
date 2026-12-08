using System.Globalization;

namespace Documents.Abstractions;

/// <summary>
/// Todo lo que un documento necesita y que no son sus datos: cómo se ve, en qué cultura se
/// formatean los números, en qué zona horaria se leen las fechas y cuándo se generó.
/// </summary>
public sealed record DocumentContext
{
    public required DocumentTheme Theme { get; init; }

    public CultureInfo Culture { get; init; } = CultureInfo.InvariantCulture;

    public TimeZoneInfo TimeZone { get; init; } = TimeZoneInfo.Utc;

    public DateTimeOffset GeneratedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>Alcance de lo exportado ("Sede Cusco", "Todas las sedes"). Va en la cabecera.</summary>
    public string? Scope { get; init; }

    /// <summary>Pasa un instante a la zona del documento. Las fechas se guardan en UTC.</summary>
    public DateTimeOffset ToLocal(DateTimeOffset value) =>
        TimeZoneInfo.ConvertTime(value, TimeZone);

    public static DocumentContext ForTheme(DocumentTheme theme) => new() { Theme = theme };
}
