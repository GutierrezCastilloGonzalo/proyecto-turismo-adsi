using Documents.Abstractions.Tabular;

namespace Documents.Abstractions;

/// <summary>
/// Lo único que toca un caso de uso. Pide un documento por su clave y un formato; no sabe quién lo
/// dibuja ni con qué.
/// </summary>
public interface IDocumentExporter
{
    /// <summary>Genera en memoria. Cómodo, y suficiente mientras el documento no sea enorme.</summary>
    ValueTask<RenderedDocument> ExportAsync<TData>(
        string key,
        ExportFormat format,
        TData data,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Escribe directo sobre el destino —el body de la respuesta, un archivo— sin pasar por un
    /// buffer intermedio. Es la vía para un listado grande.
    /// </summary>
    ValueTask<DocumentDescriptor> ExportToAsync<TData>(
        string key,
        ExportFormat format,
        TData data,
        Stream destination,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Atajo para lo que sí es repetitivo: una grilla exportada tal cual. El mismo
    /// <see cref="TabularDocument"/> sale en los tres formatos sin tocarlo.
    /// </summary>
    ValueTask<RenderedDocument> ExportAsync(
        TabularDocument table,
        ExportFormat format,
        CancellationToken cancellationToken = default
    ) => ExportAsync(TabularDocument.RendererKey, format, table, cancellationToken);

    ValueTask<DocumentDescriptor> ExportToAsync(
        TabularDocument table,
        ExportFormat format,
        Stream destination,
        CancellationToken cancellationToken = default
    ) => ExportToAsync(TabularDocument.RendererKey, format, table, destination, cancellationToken);
}
