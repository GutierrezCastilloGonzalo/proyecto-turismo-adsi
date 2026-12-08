using System.Text;

namespace Documents.Csv;

/// <summary>
/// Escritor CSV según RFC 4180. Escribe a medida que recibe: nunca arma el archivo en memoria.
/// </summary>
/// <remarks>
/// El separador por defecto es <c>;</c> y no la coma. Excel interpreta el separador según la
/// configuración regional del equipo, y en es-PE espera punto y coma: con coma, el archivo se abre
/// con todo apelmazado en la columna A. El BOM va por la misma razón — sin él Excel no reconoce
/// UTF-8 y los acentos salen rotos.
/// </remarks>
public sealed class CsvWriter(Stream output, char delimiter = ';', bool writeByteOrderMark = true)
    : IAsyncDisposable
{
    private readonly StreamWriter _writer = new(
        output,
        new UTF8Encoding(encoderShouldEmitUTF8Identifier: writeByteOrderMark),
        bufferSize: 8192,
        leaveOpen: true
    );

    private bool _firstFieldInRow = true;

    public async ValueTask WriteFieldAsync(
        string? value,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_firstFieldInRow)
            await _writer.WriteAsync(delimiter);

        _firstFieldInRow = false;

        if (string.IsNullOrEmpty(value))
            return;

        await _writer.WriteAsync(Escape(value));
    }

    public async ValueTask WriteRowAsync(
        IEnumerable<string?> values,
        CancellationToken cancellationToken = default
    )
    {
        foreach (var value in values)
            await WriteFieldAsync(value, cancellationToken);

        await EndRowAsync(cancellationToken);
    }

    public async ValueTask EndRowAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await _writer.WriteAsync("\r\n");
        _firstFieldInRow = true;
    }

    public ValueTask FlushAsync(CancellationToken cancellationToken = default) =>
        new(_writer.FlushAsync(cancellationToken));

    private string Escape(string value)
    {
        var needsQuotes =
            value.IndexOf(delimiter) >= 0
            || value.IndexOf('"') >= 0
            || value.IndexOf('\n') >= 0
            || value.IndexOf('\r') >= 0
            // Un espacio al borde se pierde sin comillas, y con él la alineación de la columna.
            || value[0] == ' '
            || value[^1] == ' ';

        return needsQuotes ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
    }

    public async ValueTask DisposeAsync()
    {
        await _writer.FlushAsync();
        await _writer.DisposeAsync();
    }
}
