namespace Documents.Abstractions;

/// <summary>
/// No hay renderer para esa combinación. Es un error de programación —falta registrarlo—, no una
/// entrada inválida del usuario, y por eso no se cae en un formato por defecto.
/// </summary>
public sealed class DocumentRendererNotFoundException(
    string key,
    ExportFormat format,
    string? detail = null
)
    : Exception(
        detail
            ?? $"No hay ningún renderer registrado para el documento '{key}' en formato {format}."
    )
{
    public string Key { get; } = key;

    public ExportFormat Format { get; } = format;
}

/// <summary>El renderer existía pero falló al dibujar.</summary>
public sealed class DocumentRenderException(string key, ExportFormat format, Exception inner)
    : Exception($"Falló la generación del documento '{key}' en formato {format}.", inner)
{
    public string Key { get; } = key;

    public ExportFormat Format { get; } = format;
}
