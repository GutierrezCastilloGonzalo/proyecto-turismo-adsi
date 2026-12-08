namespace Documents.Abstractions;

/// <summary>
/// Identidad visual ya resuelta. No conoce entidades ni conceptos de negocio: quien la produce es
/// <see cref="IDocumentThemeProvider"/>, que sí puede leer la configuración de la agencia.
/// </summary>
public sealed record DocumentTheme(
    string BrandName,
    DocumentPalette Palette,
    byte[]? Logo = null,
    string FontFamily = "Helvetica"
)
{
    public static DocumentTheme Default { get; } = new("Tourism Hub", DocumentPalette.Create());
}

/// <summary>
/// Colores del documento. Se construye con <see cref="Create"/>, que normaliza el hex y descarta
/// los que no alcanzan contraste legible — un color de marca lindo en pantalla puede ser ilegible
/// impreso en blanco, y ahí no hay modo oscuro que valga.
/// </summary>
public sealed record DocumentPalette(
    string Primary,
    string Secondary,
    string Accent,
    string Heading,
    string Text,
    string Surface,
    string SurfaceMuted,
    string Border,
    string Positive,
    string Negative,
    string Warning,
    string Information
)
{
    public const string DefaultPrimary = "#3F5D4A";
    public const string DefaultSecondary = "#58534E";
    public const string DefaultAccent = "#C5A880";
    public const string DefaultHeading = "#1A1817";
    public const string DefaultText = "#1A1817";
    public const string DefaultSurface = PaperWhite;
    public const string DefaultSurfaceMuted = "#F7F3EC";
    public const string DefaultBorder = "#D9D2C6";
    public const string DefaultPositive = "#2F7A55";
    public const string DefaultNegative = "#A83A32";
    public const string DefaultWarning = "#9A6B12";
    public const string DefaultInformation = "#2F6285";

    private const string PaperWhite = "#FFFFFF";
    private const double MinimumContrast = 4.5;

    public static DocumentPalette Create(
        string? primary = null,
        string? secondary = null,
        string? accent = null,
        string? heading = null,
        string? text = null,
        string? surface = null,
        string? surfaceMuted = null,
        string? border = null,
        string? positive = null,
        string? negative = null,
        string? warning = null,
        string? information = null
    ) =>
        new(
            Readable(primary, DefaultPrimary),
            Readable(secondary, DefaultSecondary),
            // El acento se usa en detalles, no como fondo de texto blanco: no se le exige contraste.
            Normalize(accent, DefaultAccent),
            Readable(heading, DefaultHeading),
            Readable(text, DefaultText),
            Normalize(surface, DefaultSurface),
            Normalize(surfaceMuted, DefaultSurfaceMuted),
            Normalize(border, DefaultBorder),
            Normalize(positive, DefaultPositive),
            Normalize(negative, DefaultNegative),
            Normalize(warning, DefaultWarning),
            Normalize(information, DefaultInformation)
        );

    private static string Readable(string? value, string fallback)
    {
        var color = Normalize(value, fallback);
        return ContrastRatio(color, PaperWhite) >= MinimumContrast ? color : fallback;
    }

    private static string Normalize(string? value, string fallback)
    {
        if (string.IsNullOrWhiteSpace(value))
            return fallback;

        var normalized = value.Trim();
        if (normalized[0] != '#')
            normalized = $"#{normalized}";

        // Se acepta la forma corta #ABC porque es la que suele pegar un diseñador.
        if (normalized.Length == 4 && normalized[1..].All(Uri.IsHexDigit))
        {
            normalized =
                $"#{normalized[1]}{normalized[1]}{normalized[2]}{normalized[2]}{normalized[3]}{normalized[3]}";
        }

        if (normalized.Length != 7 || !normalized[1..].All(Uri.IsHexDigit))
            return fallback;

        return normalized.ToUpperInvariant();
    }

    private static double ContrastRatio(string first, string second)
    {
        var a = RelativeLuminance(first);
        var b = RelativeLuminance(second);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double RelativeLuminance(string color)
    {
        var red = Convert.ToInt32(color[1..3], 16) / 255d;
        var green = Convert.ToInt32(color[3..5], 16) / 255d;
        var blue = Convert.ToInt32(color[5..7], 16) / 255d;
        return 0.2126 * Linearize(red) + 0.7152 * Linearize(green) + 0.0722 * Linearize(blue);
    }

    private static double Linearize(double value) =>
        value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
}

/// <summary>
/// Puerto: la infraestructura traduce la configuración de la organización a un tema ya resuelto
/// antes de que se dibuje nada.
/// </summary>
public interface IDocumentThemeProvider
{
    ValueTask<DocumentTheme> GetAsync(CancellationToken cancellationToken = default);
}
