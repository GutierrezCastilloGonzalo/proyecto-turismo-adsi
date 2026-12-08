using System.Globalization;
using Documents.Abstractions;
using Microsoft.Extensions.Options;

namespace Documents.Infrastructure;

/// <summary>
/// Resuelve (clave, formato) contra los renderers registrados. El índice se arma una vez, en el
/// constructor: una combinación duplicada revienta al levantar la app y no en la primera descarga.
/// </summary>
public sealed class DocumentExporter : IDocumentExporter
{
    private readonly Dictionary<(string Key, ExportFormat Format), IDocumentRenderer> _renderers;
    private readonly IDocumentThemeProvider _themes;
    private readonly IOptionsMonitor<DocumentsOptions> _options;

    public DocumentExporter(
        IEnumerable<IDocumentRenderer> renderers,
        IDocumentThemeProvider themes,
        IOptionsMonitor<DocumentsOptions> options
    )
    {
        _themes = themes;
        _options = options;
        _renderers = [];

        foreach (var renderer in renderers)
        {
            var slot = (renderer.Key, renderer.Format);
            if (_renderers.TryGetValue(slot, out var existing))
            {
                throw new InvalidOperationException(
                    $"Hay dos renderers para el documento '{renderer.Key}' en formato {renderer.Format}: "
                        + $"{existing.GetType().FullName} y {renderer.GetType().FullName}."
                );
            }

            _renderers[slot] = renderer;
        }
    }

    public async ValueTask<RenderedDocument> ExportAsync<TData>(
        string key,
        ExportFormat format,
        TData data,
        CancellationToken cancellationToken = default
    )
    {
        var buffer = new MemoryStream();
        try
        {
            var descriptor = await ExportToAsync(key, format, data, buffer, cancellationToken);
            buffer.Position = 0;
            return new RenderedDocument(buffer, descriptor.ContentType, descriptor.FileName);
        }
        catch
        {
            await buffer.DisposeAsync();
            throw;
        }
    }

    public async ValueTask<DocumentDescriptor> ExportToAsync<TData>(
        string key,
        ExportFormat format,
        TData data,
        Stream destination,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(destination);

        var renderer = Resolve<TData>(key, format);
        var context = await BuildContextAsync(cancellationToken);

        try
        {
            await renderer.RenderAsync(data, context, destination, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new DocumentRenderException(key, format, ex);
        }

        var fileName = DocumentText.FileName(
            renderer.FileName(data, context),
            $"{key}{format.Extension()}"
        );

        return new DocumentDescriptor(format.ContentType(), fileName);
    }

    private IDocumentRenderer<TData> Resolve<TData>(string key, ExportFormat format)
    {
        if (!_renderers.TryGetValue((key, format), out var renderer))
        {
            var available = _renderers
                .Keys.Where(slot => slot.Key == key)
                .Select(slot => slot.Format.ToString())
                .ToArray();

            throw new DocumentRendererNotFoundException(
                key,
                format,
                available.Length == 0
                    ? null
                    : $"El documento '{key}' existe pero no en formato {format}. Disponibles: {string.Join(", ", available)}."
            );
        }

        if (renderer is not IDocumentRenderer<TData> typed)
        {
            throw new DocumentRendererNotFoundException(
                key,
                format,
                $"El renderer '{key}' ({renderer.GetType().Name}) no acepta datos de tipo {typeof(TData).Name}."
            );
        }

        return typed;
    }

    private async ValueTask<DocumentContext> BuildContextAsync(CancellationToken cancellationToken)
    {
        var options = _options.CurrentValue;
        var theme = await _themes.GetAsync(cancellationToken);

        return new DocumentContext
        {
            Theme = theme,
            Culture = ResolveCulture(options.Culture),
            TimeZone = ResolveTimeZone(options.TimeZone),
            GeneratedAt = DateTimeOffset.UtcNow,
        };
    }

    private static CultureInfo ResolveCulture(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return CultureInfo.InvariantCulture;

        try
        {
            return CultureInfo.GetCultureInfo(name);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }

    private static TimeZoneInfo ResolveTimeZone(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return TimeZoneInfo.Utc;

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }
}
