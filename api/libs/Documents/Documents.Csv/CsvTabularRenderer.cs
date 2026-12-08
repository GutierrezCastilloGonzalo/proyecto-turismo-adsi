using Documents.Abstractions;
using Documents.Abstractions.Tabular;

namespace Documents.Csv;

/// <summary>
/// El atajo tabular en CSV. Va crudo a propósito: sin título ni metadatos, porque un CSV se abre
/// para procesarlo y una fila de adorno antes de la cabecera rompe cualquier import.
/// </summary>
public sealed class CsvTabularRenderer : DocumentRenderer<TabularDocument>
{
    public override string Key => TabularDocument.RendererKey;

    public override ExportFormat Format => ExportFormat.Csv;

    protected override string FileBaseName(TabularDocument data, DocumentContext context) =>
        data.FileBaseName ?? DocumentText.Slug(data.Title, TabularDocument.RendererKey);

    public override async ValueTask RenderAsync(
        TabularDocument data,
        DocumentContext context,
        Stream output,
        CancellationToken cancellationToken = default
    )
    {
        await using var writer = new CsvWriter(output);

        await writer.WriteRowAsync(
            data.Columns.Select(column => DocumentText.Safe(column.Header)),
            cancellationToken
        );

        var totals = new TabularTotalsAccumulator(data.Columns);

        foreach (var row in data.Rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            totals.Observe(row);

            for (var index = 0; index < data.Columns.Count; index++)
            {
                var value = index < row.Count ? row[index] : null;
                var text = DocumentValues.Text(value, data.Columns[index].Kind, context);
                await writer.WriteFieldAsync(DocumentText.Safe(text), cancellationToken);
            }

            await writer.EndRowAsync(cancellationToken);
        }

        if (totals.Enabled && totals.RowCount > 0)
            await WriteTotalsAsync(writer, data, context, totals, cancellationToken);

        await writer.FlushAsync(cancellationToken);
    }

    private static async ValueTask WriteTotalsAsync(
        CsvWriter writer,
        TabularDocument data,
        DocumentContext context,
        TabularTotalsAccumulator totals,
        CancellationToken cancellationToken
    )
    {
        var labelColumn = totals.LabelColumn;

        for (var index = 0; index < data.Columns.Count; index++)
        {
            if (index == labelColumn)
            {
                await writer.WriteFieldAsync("Total", cancellationToken);
                continue;
            }

            var value = totals.ValueAt(index);
            await writer.WriteFieldAsync(
                value is null
                    ? string.Empty
                    : DocumentValues.Text(value, totals.KindAt(index), context),
                cancellationToken
            );
        }

        await writer.EndRowAsync(cancellationToken);
    }
}
