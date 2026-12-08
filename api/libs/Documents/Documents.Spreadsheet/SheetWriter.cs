using ClosedXML.Excel;
using Documents.Abstractions;
using Documents.Abstractions.Tabular;

namespace Documents.Spreadsheet;

/// <summary>
/// Escribe una hoja llevando el cursor de filas por dentro.
/// </summary>
/// <remarks>
/// En la librería de la que salió esta, cada helper devolvía la fila siguiente y el llamador tenía
/// que ir encadenando <c>row = WriteKpis(row, ...)</c>. Un olvido y dos secciones se pisaban. Acá
/// el cursor es de la hoja; <see cref="Row"/> queda expuesto sólo para quien necesite escribir una
/// celda suelta con la API de ClosedXML.
/// </remarks>
public sealed class SheetWriter(IXLWorksheet sheet, DocumentContext context)
{
    public IXLWorksheet Sheet { get; } = sheet;

    public DocumentContext Context { get; } = context;

    public int Row { get; private set; } = 1;

    private DocumentPalette Palette => Context.Theme.Palette;

    public SheetWriter Skip(int rows = 1)
    {
        Row += Math.Max(rows, 0);
        return this;
    }

    /// <summary>Banda de título con la marca, el alcance y la fecha de generación.</summary>
    public SheetWriter Header(string title, string? description = null, int width = 8)
    {
        width = Math.Max(width, 1);

        var titleRange = Sheet.Range(Row, 1, Row + 1, width).Merge();
        titleRange.Value = DocumentText.Safe(title);
        titleRange.Style.Fill.BackgroundColor = Hex(Palette.Primary);
        titleRange.Style.Font.FontColor = XLColor.White;
        titleRange.Style.Font.FontSize = 18;
        titleRange.Style.Font.Bold = true;
        titleRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        Sheet.Row(Row).Height = 26;
        Row += 2;

        if (!string.IsNullOrWhiteSpace(description))
        {
            var subtitle = Sheet.Range(Row, 1, Row, width).Merge();
            subtitle.Value = DocumentText.Safe(description);
            subtitle.Style.Font.FontColor = Hex(Palette.Heading);
            subtitle.Style.Alignment.WrapText = true;
            Sheet.Row(Row).Height = 26;
            Row++;
        }

        var meta = Sheet.Range(Row, 1, Row, width);
        meta.Style.Fill.BackgroundColor = Hex(Palette.SurfaceMuted);
        meta.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        meta.Style.Border.OutsideBorderColor = Hex(Palette.Border);

        Sheet.Cell(Row, 1).Value = "Marca";
        Sheet.Cell(Row, 1).Style.Font.Bold = true;
        Sheet.Cell(Row, 2).Value = DocumentText.Safe(Context.Theme.BrandName);

        if (width >= 5)
        {
            Sheet.Cell(Row, 4).Value = "Alcance";
            Sheet.Cell(Row, 4).Style.Font.Bold = true;
            Sheet.Cell(Row, 5).Value = DocumentText.Safe(Context.Scope ?? "Todos");
        }

        if (width >= 8)
        {
            Sheet.Cell(Row, 7).Value = "Generado";
            Sheet.Cell(Row, 7).Style.Font.Bold = true;
            Sheet.Cell(Row, 8).Value = Context.ToLocal(Context.GeneratedAt).DateTime;
            Sheet.Cell(Row, 8).Style.DateFormat.Format = DocumentValues.ExcelNumberFormat(
                DocumentValueKind.DateTime
            );
        }

        Row += 2;
        TryAddLogo(width);
        return this;
    }

    public SheetWriter SectionTitle(string title, int width)
    {
        var range = Sheet.Range(Row, 1, Row, Math.Max(width, 1)).Merge();
        range.Value = DocumentText.Safe(title);
        range.Style.Fill.BackgroundColor = Hex(Palette.Secondary);
        range.Style.Font.FontColor = XLColor.White;
        range.Style.Font.Bold = true;
        range.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        Sheet.Row(Row).Height = 20;
        Row++;
        return this;
    }

    public SheetWriter Kpis(
        IReadOnlyList<(string Label, object? Value, DocumentValueKind Kind)> kpis,
        int perRow = 4
    )
    {
        perRow = Math.Max(perRow, 1);

        for (var index = 0; index < kpis.Count; index++)
        {
            var row = Row + index / perRow * 3;
            var column = 1 + index % perRow * 2;
            var (label, value, kind) = kpis[index];

            var labelRange = Sheet.Range(row, column, row, column + 1).Merge();
            labelRange.Value = DocumentText.Safe(label);
            labelRange.Style.Fill.BackgroundColor = Hex(Palette.SurfaceMuted);
            labelRange.Style.Font.FontColor = Hex(Palette.Heading);
            labelRange.Style.Font.Bold = true;
            labelRange.Style.Font.FontSize = 9;
            labelRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            var valueRange = Sheet.Range(row + 1, column, row + 1, column + 1).Merge();
            SetCell(valueRange.FirstCell(), value, kind);
            valueRange.Style.Fill.BackgroundColor = Hex(Palette.Surface);
            valueRange.Style.Font.FontColor = Hex(Palette.Primary);
            valueRange.Style.Font.Bold = true;
            valueRange.Style.Font.FontSize = 14;
            valueRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            valueRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            valueRange.Style.Border.OutsideBorderColor = Hex(Palette.Border);
        }

        if (kpis.Count > 0)
            Row += (kpis.Count + perRow - 1) / perRow * 3;

        return this;
    }

    /// <summary>
    /// Escribe la tabla completa —cabecera, filas, totales— y deja la hoja lista: fila congelada,
    /// autofiltro, anchos y configuración de impresión.
    /// </summary>
    public SheetWriter Table(
        IReadOnlyList<TabularColumn> columns,
        IEnumerable<IReadOnlyList<object?>> rows,
        string? emptyMessage = null,
        XLPageOrientation orientation = XLPageOrientation.Landscape
    )
    {
        var headerRow = Row;

        for (var index = 0; index < columns.Count; index++)
        {
            var cell = Sheet.Cell(headerRow, index + 1);
            cell.Value = DocumentText.Safe(columns[index].Header);
            cell.Style.Fill.BackgroundColor = Hex(Palette.Primary);
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Font.Bold = true;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Alignment.WrapText = true;
        }

        Sheet.Row(headerRow).Height = 24;
        Row++;

        var totals = new TabularTotalsAccumulator(columns);
        var firstDataRow = Row;

        foreach (var values in rows)
        {
            totals.Observe(values);

            for (var index = 0; index < columns.Count; index++)
            {
                var value = index < values.Count ? values[index] : null;
                SetCell(Sheet.Cell(Row, index + 1), value, columns[index].Kind);
                Align(Sheet.Cell(Row, index + 1), columns[index].EffectiveAlign);
            }

            var range = Sheet.Range(Row, 1, Row, columns.Count);
            range.Style.Border.BottomBorder = XLBorderStyleValues.Hair;
            range.Style.Border.BottomBorderColor = Hex(Palette.Border);
            if ((Row - firstDataRow) % 2 == 1)
                range.Style.Fill.BackgroundColor = Hex(Palette.SurfaceMuted);

            Row++;
        }

        if (totals.RowCount == 0)
        {
            var empty = Sheet.Range(Row, 1, Row, columns.Count).Merge();
            empty.Value = emptyMessage ?? "Sin datos.";
            empty.Style.Fill.BackgroundColor = Hex(Palette.SurfaceMuted);
            empty.Style.Font.FontColor = Hex(Palette.Text);
            empty.Style.Font.Italic = true;
            Row++;
        }
        else if (totals.Enabled)
        {
            WriteTotalsRow(columns, totals);
        }

        Finish(headerRow, columns.Count, orientation);
        return this;
    }

    private void WriteTotalsRow(
        IReadOnlyList<TabularColumn> columns,
        TabularTotalsAccumulator totals
    )
    {
        var labelColumn = totals.LabelColumn;

        for (var index = 0; index < columns.Count; index++)
        {
            var cell = Sheet.Cell(Row, index + 1);

            if (index == labelColumn)
                cell.Value = "Total";
            else
                SetCell(cell, totals.ValueAt(index), totals.KindAt(index));

            Align(cell, columns[index].EffectiveAlign);
        }

        var range = Sheet.Range(Row, 1, Row, columns.Count);
        range.Style.Font.Bold = true;
        range.Style.Fill.BackgroundColor = Hex(Palette.SurfaceMuted);
        range.Style.Border.TopBorder = XLBorderStyleValues.Thin;
        range.Style.Border.TopBorderColor = Hex(Palette.Primary);
        Row++;
    }

    private void Finish(int headerRow, int columnCount, XLPageOrientation orientation)
    {
        var lastRow = Math.Max(headerRow, Row - 1);

        Sheet.SheetView.FreezeRows(headerRow);
        Sheet.Range(headerRow, 1, lastRow, columnCount).SetAutoFilter();
        Sheet.PageSetup.PageOrientation = orientation;
        Sheet.PageSetup.FitToPages(1, 0);
        Sheet.PageSetup.SetRowsToRepeatAtTop(headerRow, headerRow);
        Sheet.PageSetup.Header.Center.AddText(DocumentText.Safe(Context.Theme.BrandName));
        Sheet.PageSetup.Footer.Center.AddText("Página &P de &N");
        Sheet.Columns(1, columnCount).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        Sheet.Columns(1, columnCount).AdjustToContents();

        for (var column = 1; column <= columnCount; column++)
            Sheet.Column(column).Width = Math.Clamp(Sheet.Column(column).Width, 10, 42);

        Sheet.Style.Font.FontColor = Hex(Palette.Text);
    }

    private void SetCell(IXLCell cell, object? value, DocumentValueKind kind)
    {
        var typed = DocumentValues.Typed(value, kind, Context);

        if (typed is null)
        {
            cell.Value = DocumentText.Safe(DocumentValues.Text(value, kind, Context));
            return;
        }

        // Los números y las fechas van tipados para que la hoja los pueda sumar y ordenar.
        switch (typed)
        {
            case decimal number:
                cell.Value = number;
                break;
            case DateTime date:
                cell.Value = date;
                break;
            case bool flag:
                cell.Value = flag;
                break;
            default:
                cell.Value = DocumentText.Safe(typed.ToString());
                break;
        }

        var format = DocumentValues.ExcelNumberFormat(kind);
        if (!string.IsNullOrEmpty(format))
            cell.Style.NumberFormat.Format = format;
    }

    private static void Align(IXLCell cell, TabularAlign align) =>
        cell.Style.Alignment.Horizontal = align switch
        {
            TabularAlign.Right => XLAlignmentHorizontalValues.Right,
            TabularAlign.Center => XLAlignmentHorizontalValues.Center,
            _ => XLAlignmentHorizontalValues.Left,
        };

    private void TryAddLogo(int width)
    {
        if (Context.Theme.Logo is not { Length: > 0 } data || width < 7)
            return;

        try
        {
            using var stream = new MemoryStream(data, writable: false);
            Sheet.AddPicture(stream).MoveTo(Sheet.Cell(1, width - 1)).WithSize(92, 52);
        }
        catch (Exception ex)
            when (ex is ArgumentException or InvalidDataException or NotSupportedException)
        {
            // Un logo que ClosedXML no sabe leer no puede tumbar el reporte.
        }
    }

    private static XLColor Hex(string color) => XLColor.FromHtml(color);
}
