using ClosedXML.Excel;
using Documents.Abstractions;

namespace Documents.Spreadsheet;

/// <summary>
/// Base para un documento .xlsx. Aplica el tema y guarda; lo que va adentro lo decide
/// <see cref="Compose"/>, con la API de ClosedXML entera a disposición.
/// </summary>
public abstract class XlsxRenderer<TData> : DocumentRenderer<TData>
{
    public sealed override ExportFormat Format => ExportFormat.Xlsx;

    public override ValueTask RenderAsync(
        TData data,
        DocumentContext context,
        Stream output,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var workbook = new XLWorkbook();
        workbook.Style.Font.FontName = context.Theme.FontFamily;

        Compose(workbook, data, context);

        if (!workbook.Worksheets.Any())
            workbook.Worksheets.Add("Hoja 1");

        workbook.SaveAs(output);
        return ValueTask.CompletedTask;
    }

    protected abstract void Compose(XLWorkbook workbook, TData data, DocumentContext context);

    /// <summary>Agrega una hoja ya enganchada al cursor y al tema.</summary>
    protected static SheetWriter AddSheet(XLWorkbook workbook, string name, DocumentContext context)
    {
        var sheet = workbook.Worksheets.Add(SheetName(name));
        sheet.Style.Font.FontName = context.Theme.FontFamily;
        return new SheetWriter(sheet, context);
    }

    /// <summary>Excel no acepta <c>: \ / ? * [ ]</c> ni más de 31 caracteres en el nombre de hoja.</summary>
    private static string SheetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "Hoja 1";

        var clean = name.Trim();
        foreach (var invalid in new[] { ':', '\\', '/', '?', '*', '[', ']' })
            clean = clean.Replace(invalid, ' ');

        clean = clean.Trim();
        return clean.Length <= 31 ? clean : clean[..31];
    }
}
