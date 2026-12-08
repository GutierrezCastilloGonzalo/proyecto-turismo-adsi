using Documents.Abstractions;
using Documents.Abstractions.Tabular;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace Documents.Pdf;

/// <summary>
/// Piezas sueltas para armar un PDF. Son opcionales: están para que doce documentos distintos se
/// vean de la misma familia, no para encerrarlos en un layout.
/// </summary>
public static class PdfKit
{
    public static void Header(
        ColumnDescriptor column,
        string title,
        string? subtitle,
        DocumentContext context
    )
    {
        var theme = context.Theme;

        column
            .Item()
            .Row(row =>
            {
                row.RelativeItem()
                    .Column(text =>
                    {
                        text.Item()
                            .Text(theme.BrandName)
                            .FontSize(9)
                            .SemiBold()
                            .FontColor(theme.Palette.Secondary);

                        text.Item()
                            .PaddingTop(2)
                            .Text(title)
                            .FontSize(16)
                            .Bold()
                            .FontColor(theme.Palette.Heading);

                        if (!string.IsNullOrWhiteSpace(subtitle))
                        {
                            text.Item()
                                .PaddingTop(2)
                                .Text(subtitle)
                                .FontSize(9)
                                .FontColor(theme.Palette.Text);
                        }
                    });

                if (theme.Logo is { Length: > 0 } logo)
                    row.ConstantItem(90).AlignRight().AlignMiddle().Image(logo);
            });

        column
            .Item()
            .PaddingTop(6)
            .BorderBottom(1)
            .BorderColor(theme.Palette.Border)
            .PaddingBottom(4)
            .Text(MetaLine(context))
            .FontSize(8)
            .FontColor(theme.Palette.Secondary);
    }

    public static void Footer(IContainer container, DocumentContext context)
    {
        var theme = context.Theme;

        container
            .PaddingTop(4)
            .BorderTop(1)
            .BorderColor(theme.Palette.Border)
            .PaddingTop(4)
            .Row(row =>
            {
                row.RelativeItem()
                    .Text(theme.BrandName)
                    .FontSize(8)
                    .FontColor(theme.Palette.Secondary);

                row.RelativeItem()
                    .AlignRight()
                    .Text(text =>
                    {
                        text.DefaultTextStyle(style =>
                            style.FontSize(8).FontColor(theme.Palette.Secondary)
                        );
                        text.Span("Página ");
                        text.CurrentPageNumber();
                        text.Span(" de ");
                        text.TotalPages();
                    });
            });
    }

    /// <summary>Dibuja un <see cref="TabularDocument"/> con encabezado, cebra y fila de totales.</summary>
    public static void Table(
        IContainer container,
        IReadOnlyList<TabularColumn> columns,
        IEnumerable<IReadOnlyList<object?>> rows,
        DocumentContext context,
        string? emptyMessage = null
    )
    {
        var totals = new TabularTotalsAccumulator(columns);
        var theme = context.Theme;

        // QuestPDF necesita conocer las filas de antemano para paginar, así que acá sí se
        // materializa. Un export enorme se pide en xlsx o csv, que van por streaming.
        var materialized = rows.ToList();
        foreach (var row in materialized)
            totals.Observe(row);

        if (materialized.Count == 0)
        {
            container
                .Background(theme.Palette.SurfaceMuted)
                .Padding(10)
                .Text(emptyMessage ?? "Sin datos.")
                .Italic()
                .FontColor(theme.Palette.Text);
            return;
        }

        container.Table(table =>
        {
            table.ColumnsDefinition(definition =>
            {
                foreach (var column in columns)
                {
                    if (column.Width is { } width)
                        definition.ConstantColumn((float)width);
                    else
                        definition.RelativeColumn();
                }
            });

            table.Header(header =>
            {
                foreach (var column in columns)
                {
                    header
                        .Cell()
                        .Element(cell => HeaderCell(cell, theme))
                        .AlignHorizontal(column.EffectiveAlign)
                        .Text(column.Header);
                }
            });

            for (var index = 0; index < materialized.Count; index++)
            {
                var values = materialized[index];
                var background =
                    index % 2 == 1 ? theme.Palette.SurfaceMuted : theme.Palette.Surface;

                for (var position = 0; position < columns.Count; position++)
                {
                    var value = position < values.Count ? values[position] : null;

                    table
                        .Cell()
                        .Element(cell => BodyCell(cell, theme, background))
                        .AlignHorizontal(columns[position].EffectiveAlign)
                        .Text(DocumentValues.Text(value, columns[position].Kind, context));
                }
            }

            if (!totals.Enabled)
                return;

            var labelColumn = totals.LabelColumn;

            for (var position = 0; position < columns.Count; position++)
            {
                var text =
                    position == labelColumn ? "Total"
                    : totals.ValueAt(position) is { } value
                        ? DocumentValues.Text(value, totals.KindAt(position), context)
                    : string.Empty;

                table
                    .Cell()
                    .Element(cell => TotalCell(cell, theme))
                    .AlignHorizontal(columns[position].EffectiveAlign)
                    .Text(text)
                    .SemiBold();
            }
        });
    }

    public static IContainer HeaderCell(IContainer container, DocumentTheme theme) =>
        container
            .Background(theme.Palette.Primary)
            .PaddingVertical(5)
            .PaddingHorizontal(4)
            .DefaultTextStyle(style => style.SemiBold().FontSize(8.5f).FontColor("#FFFFFF"));

    public static IContainer BodyCell(
        IContainer container,
        DocumentTheme theme,
        string background
    ) =>
        container
            .Background(background)
            .BorderBottom(0.5f)
            .BorderColor(theme.Palette.Border)
            .PaddingVertical(4)
            .PaddingHorizontal(4);

    public static IContainer TotalCell(IContainer container, DocumentTheme theme) =>
        container
            .Background(theme.Palette.SurfaceMuted)
            .BorderTop(1)
            .BorderColor(theme.Palette.Primary)
            .PaddingVertical(5)
            .PaddingHorizontal(4);

    private static IContainer AlignHorizontal(this IContainer container, TabularAlign align) =>
        align switch
        {
            TabularAlign.Right => container.AlignRight(),
            TabularAlign.Center => container.AlignCenter(),
            _ => container.AlignLeft(),
        };

    private static string MetaLine(DocumentContext context)
    {
        var generated = context.ToLocal(context.GeneratedAt).ToString("dd/MM/yyyy HH:mm");
        return string.IsNullOrWhiteSpace(context.Scope)
            ? $"Generado el {generated}"
            : $"{context.Scope}  ·  Generado el {generated}";
    }
}
