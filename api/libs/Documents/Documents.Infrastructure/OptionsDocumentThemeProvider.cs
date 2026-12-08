using Documents.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Documents.Infrastructure;

/// <summary>
/// Tema salido de la configuración. Un módulo que necesite branding por organización registra su
/// propio <see cref="IDocumentThemeProvider"/> y éste queda de lado.
/// </summary>
public sealed class OptionsDocumentThemeProvider(
    IOptionsMonitor<DocumentsOptions> options,
    ILogger<OptionsDocumentThemeProvider> logger
) : IDocumentThemeProvider
{
    private DocumentTheme? _cached;
    private string? _cachedFrom;

    public ValueTask<DocumentTheme> GetAsync(CancellationToken cancellationToken = default)
    {
        var current = options.CurrentValue;
        var signature =
            $"{current.BrandName}|{current.Primary}|{current.Secondary}|{current.Accent}|{current.Heading}|{current.Text}|{current.Surface}|{current.SurfaceMuted}|{current.Border}|{current.Positive}|{current.Negative}|{current.Warning}|{current.Information}|{current.LogoPath}|{current.FontFamily}";

        if (_cached is not null && _cachedFrom == signature)
            return ValueTask.FromResult(_cached);

        var theme = new DocumentTheme(
            current.BrandName,
            DocumentPalette.Create(
                current.Primary,
                current.Secondary,
                current.Accent,
                current.Heading,
                current.Text,
                current.Surface,
                current.SurfaceMuted,
                current.Border,
                current.Positive,
                current.Negative,
                current.Warning,
                current.Information
            ),
            ReadLogo(current.LogoPath),
            current.FontFamily
        );

        _cached = theme;
        _cachedFrom = signature;
        return ValueTask.FromResult(theme);
    }

    private byte[]? ReadLogo(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;

        try
        {
            return File.ReadAllBytes(path);
        }
        catch (Exception ex)
            when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            // Un logo ilegible no puede tumbar la generación: el documento sale sin él.
            logger.LogWarning(ex, "No se pudo leer el logo de documentos en {LogoPath}.", path);
            return null;
        }
    }
}
