namespace Documents.Infrastructure;

/// <summary>Sección <c>Branding</c> de la configuración del sistema (usada en PDFs, planillas, etc.).</summary>
public sealed class DocumentsOptions
{
    public const string SectionName = "Branding";
    public const string LegacySectionName = "Documents";

    public string BrandName { get; set; } = "Tourism Hub";

    public string? Primary { get; set; }

    public string? Secondary { get; set; }

    public string? Accent { get; set; }

    public string? Heading { get; set; }

    public string? Text { get; set; }

    public string? Surface { get; set; }

    public string? SurfaceMuted { get; set; }

    public string? Border { get; set; }

    public string? Positive { get; set; }

    public string? Negative { get; set; }

    public string? Warning { get; set; }

    public string? Information { get; set; }

    /// <summary>Ruta a un PNG o JPG. Si no existe o no se puede leer, el documento sale sin logo.</summary>
    public string? LogoPath { get; set; }

    public string FontFamily { get; set; } = "Helvetica";

    /// <summary>Cultura de números y fechas. Define cómo se lee la plata, no el idioma de los textos.</summary>
    public string Culture { get; set; } = "es-PE";

    /// <summary>Zona en la que se muestran las fechas. En la base se guardan en UTC.</summary>
    public string TimeZone { get; set; } = "America/Lima";
}
