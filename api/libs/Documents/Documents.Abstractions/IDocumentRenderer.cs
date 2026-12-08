namespace Documents.Abstractions;

/// <summary>
/// Cara no genérica, la que usa el registro del exporter. No se implementa directamente.
/// </summary>
public interface IDocumentRenderer
{
    /// <summary>Identifica el documento, no el formato: "booking-voucher", "receivables".</summary>
    string Key { get; }

    ExportFormat Format { get; }
}

/// <summary>
/// Dibuja un documento. Vive en la capa de infraestructura del módulo dueño del documento, y ahí
/// sí puede usar la API completa del motor (QuestPDF, ClosedXML): el aislamiento que importa es
/// que el caso de uso no lo conozca, no que el autor del documento pelee contra una abstracción.
/// </summary>
public interface IDocumentRenderer<in TData> : IDocumentRenderer
{
    ValueTask RenderAsync(
        TData data,
        DocumentContext context,
        Stream output,
        CancellationToken cancellationToken = default
    );

    /// <summary>Nombre sugerido, sin ruta y con extensión.</summary>
    string FileName(TData data, DocumentContext context);
}

/// <summary>
/// Base cómoda: resuelve el nombre del archivo y fija el formato. Implementar
/// <see cref="IDocumentRenderer{TData}"/> a mano sigue siendo válido para un documento que no
/// quiera nada de esto.
/// </summary>
public abstract class DocumentRenderer<TData> : IDocumentRenderer<TData>
{
    public abstract string Key { get; }

    public abstract ExportFormat Format { get; }

    public abstract ValueTask RenderAsync(
        TData data,
        DocumentContext context,
        Stream output,
        CancellationToken cancellationToken = default
    );

    public virtual string FileName(TData data, DocumentContext context) =>
        $"{FileBaseName(data, context)}-{context.ToLocal(context.GeneratedAt):yyyyMMdd-HHmm}{Format.Extension()}";

    protected virtual string FileBaseName(TData data, DocumentContext context) => Key;
}
