namespace Documents.Abstractions;

/// <summary>
/// Lo que hace falta para responder un archivo por HTTP, sin que el llamador tenga que saber en
/// qué formato se generó.
/// </summary>
public sealed record DocumentDescriptor(string ContentType, string FileName);

/// <summary>
/// Documento ya renderizado. <see cref="Content"/> viene posicionado en cero y es responsabilidad
/// de quien lo recibe cerrarlo — <c>File(...)</c> de ASP.NET Core ya lo hace.
/// </summary>
public sealed class RenderedDocument(Stream content, string contentType, string fileName)
    : IDisposable,
        IAsyncDisposable
{
    public Stream Content { get; } = content ?? throw new ArgumentNullException(nameof(content));

    public string ContentType { get; } = contentType;

    public string FileName { get; } = fileName;

    public DocumentDescriptor Descriptor => new(ContentType, FileName);

    /// <summary>Para tests y documentos chicos. Un export grande se sirve por stream.</summary>
    public byte[] ToArray()
    {
        if (Content is MemoryStream buffer)
            return buffer.ToArray();

        using var copy = new MemoryStream();
        Content.CopyTo(copy);
        return copy.ToArray();
    }

    public void Dispose() => Content.Dispose();

    public ValueTask DisposeAsync() => Content.DisposeAsync();
}
