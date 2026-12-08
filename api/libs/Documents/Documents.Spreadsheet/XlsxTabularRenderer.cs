using ClosedXML.Excel;
using Documents.Abstractions;
using Documents.Abstractions.Tabular;

namespace Documents.Spreadsheet;

/// <summary>El atajo tabular en .xlsx: cabecera con marca, la tabla, totales y hoja lista para filtrar.</summary>
public sealed class XlsxTabularRenderer : XlsxRenderer<TabularDocument>
{
    public override string Key => TabularDocument.RendererKey;

    protected override string FileBaseName(TabularDocument data, DocumentContext context) =>
        data.FileBaseName ?? DocumentText.Slug(data.Title, TabularDocument.RendererKey);

    protected override void Compose(
        XLWorkbook workbook,
        TabularDocument data,
        DocumentContext context
    )
    {
        var scoped = string.IsNullOrWhiteSpace(data.Scope)
            ? context
            : context with
            {
                Scope = data.Scope,
            };

        AddSheet(workbook, data.Title, scoped)
            .Header(data.Title, data.Description, Math.Max(data.Columns.Count, 4))
            .Table(data.Columns, data.Rows, data.EmptyMessage);
    }
}
