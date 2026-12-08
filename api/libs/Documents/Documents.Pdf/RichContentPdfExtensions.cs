using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using RichContent;

namespace Documents.Pdf;

public sealed record RichPdfTextStyle(
    string FontFamily,
    float FontSize,
    string TextColor,
    float LineHeight = 1.44f,
    float ParagraphSpacing = 4.5f,
    float ListItemSpacing = 3f,
    float ListIndent = 12f,
    bool CenterAlign = false,
    string? MarkerColor = null
);

public sealed record ItineraryTypographyProfile(
    float BodyVerticalPadding,
    float BlockSpacing,
    float PillFontSize,
    float PillPaddingX,
    float PillPaddingY,
    float PillCornerRadius,
    float DescFontSize,
    float LineHeight,
    float ParagraphSpacing,
    float ListItemSpacing,
    float DescPaddingTop
);

/// <summary>
/// QuestPDF rendering helpers for <see cref="RichBlock"/> trees parsed from RichContent HTML or plain text.
/// </summary>
public static class RichContentPdfExtensions
{
    public const string DefaultBodyFontFamily = "Lato";

    /// <summary>
    /// Resolves configured font names to an embedded, consistent body typeface when defaults
    /// like Helvetica or Montserrat are unavailable on Linux hosts.
    /// </summary>
    public static string ResolveBodyFontFamily(string? configuredFontFamily) =>
        string.IsNullOrWhiteSpace(configuredFontFamily)
        || configuredFontFamily.Equals("Helvetica", StringComparison.OrdinalIgnoreCase)
        || configuredFontFamily.Equals("Montserrat", StringComparison.OrdinalIgnoreCase)
            ? DefaultBodyFontFamily
            : configuredFontFamily;

    public static ItineraryTypographyProfile GetItineraryTypography(int blockCount) =>
        blockCount switch
        {
            <= 3 => new(
                BodyVerticalPadding: 24f,
                BlockSpacing: 16f,
                PillFontSize: 10f,
                PillPaddingX: 13f,
                PillPaddingY: 4f,
                PillCornerRadius: 10f,
                DescFontSize: 10f,
                LineHeight: 1.48f,
                ParagraphSpacing: 5f,
                ListItemSpacing: 3.5f,
                DescPaddingTop: 6f
            ),
            4 => new(
                BodyVerticalPadding: 20f,
                BlockSpacing: 12f,
                PillFontSize: 9.6f,
                PillPaddingX: 12f,
                PillPaddingY: 3.5f,
                PillCornerRadius: 9f,
                DescFontSize: 9.6f,
                LineHeight: 1.44f,
                ParagraphSpacing: 4.5f,
                ListItemSpacing: 3f,
                DescPaddingTop: 5f
            ),
            5 or 6 => new(
                BodyVerticalPadding: 16f,
                BlockSpacing: 8f,
                PillFontSize: 9.0f,
                PillPaddingX: 11f,
                PillPaddingY: 3f,
                PillCornerRadius: 8f,
                DescFontSize: 9.1f,
                LineHeight: 1.40f,
                ParagraphSpacing: 4f,
                ListItemSpacing: 2.5f,
                DescPaddingTop: 4f
            ),
            _ => new(
                BodyVerticalPadding: 14f,
                BlockSpacing: 6f,
                PillFontSize: 8.6f,
                PillPaddingX: 10f,
                PillPaddingY: 2.5f,
                PillCornerRadius: 8f,
                DescFontSize: 8.6f,
                LineHeight: 1.36f,
                ParagraphSpacing: 3.5f,
                ListItemSpacing: 2.2f,
                DescPaddingTop: 3f
            ),
        };

    public static void RenderRichBlocks(
        this ColumnDescriptor column,
        IReadOnlyList<RichBlock> blocks,
        RichPdfTextStyle style,
        int indentLevel = 0
    )
    {
        if (blocks.Count == 0)
            return;

        column.Spacing(indentLevel == 0 ? style.ParagraphSpacing : 2f);

        foreach (var block in blocks)
        {
            switch (block)
            {
                case RichParagraphBlock paragraph:
                    RenderParagraph(column.Item(), paragraph, style);
                    break;

                case RichListBlock list:
                    RenderList(column.Item(), list, style, indentLevel);
                    break;
            }
        }
    }

    public static void RenderRichHtml(
        this IContainer container,
        string? htmlOrText,
        RichPdfTextStyle style
    )
    {
        var blocks = RichContentParser.Parse(htmlOrText);
        if (blocks.Count == 0)
            return;

        container.Column(col => col.RenderRichBlocks(blocks, style));
    }

    private static void RenderParagraph(
        IContainer container,
        RichParagraphBlock paragraph,
        RichPdfTextStyle style
    )
    {
        if (paragraph.Spans.Count == 0)
            return;

        container.Text(text =>
        {
            text.DefaultTextStyle(s =>
                s.FontFamily(style.FontFamily)
                    .FontSize(style.FontSize)
                    .LineHeight(style.LineHeight)
                    .FontColor(style.TextColor)
            );

            if (style.CenterAlign)
                text.AlignCenter();

            foreach (var span in paragraph.Spans)
            {
                var run = text.Span(span.Text);
                if (span.Bold)
                    run.Bold();
                if (span.Italic)
                    run.Italic();
            }
        });
    }

    public static void RenderItinerarySectionBlock(
        this ColumnDescriptor column,
        ItineraryActivitySection section,
        ItineraryTypographyProfile typo,
        string fontFamily,
        string surfaceColor,
        string textColor,
        string? markerColor = null
    )
    {
        column
            .Item()
            .Column(block =>
            {
                block
                    .Item()
                    .Row(r =>
                    {
                        r.AutoItem()
                            .CornerRadius(typo.PillCornerRadius)
                            .Background(surfaceColor)
                            .PaddingVertical(typo.PillPaddingY)
                            .PaddingHorizontal(typo.PillPaddingX)
                            .Text(section.Title)
                            .FontFamily(fontFamily)
                            .FontSize(typo.PillFontSize)
                            .SemiBold()
                            .LetterSpacing(0.02f)
                            .FontColor(textColor);
                    });

                if (section.Content.Count > 0)
                {
                    block
                        .Item()
                        .PaddingTop(typo.DescPaddingTop)
                        .Column(contentCol =>
                            contentCol.RenderRichBlocks(
                                section.Content,
                                new RichPdfTextStyle(
                                    FontFamily: fontFamily,
                                    FontSize: typo.DescFontSize,
                                    TextColor: textColor,
                                    LineHeight: typo.LineHeight,
                                    ParagraphSpacing: typo.ParagraphSpacing,
                                    ListItemSpacing: typo.ListItemSpacing,
                                    MarkerColor: markerColor
                                )
                            )
                        );
                }
            });
    }

    private static void RenderList(
        IContainer container,
        RichListBlock list,
        RichPdfTextStyle style,
        int indentLevel
    )
    {
        if (list.Items.Count == 0)
            return;

        var markerColor = style.MarkerColor ?? style.TextColor;

        container
            .PaddingLeft(indentLevel > 0 ? style.ListIndent : 4f)
            .Column(listCol =>
            {
                listCol.Spacing(style.ListItemSpacing);
                for (var i = 0; i < list.Items.Count; i++)
                {
                    var marker = list.Ordered ? $"{i + 1}." : "•";
                    var markerWidth = list.Ordered ? 18f : 12f;
                    var item = list.Items[i];

                    listCol
                        .Item()
                        .Row(row =>
                        {
                            var markerText = row.ConstantItem(markerWidth)
                                .Text(marker)
                                .FontFamily(style.FontFamily)
                                .FontSize(style.FontSize)
                                .LineHeight(style.LineHeight)
                                .FontColor(markerColor);

                            if (list.Ordered)
                                markerText.SemiBold();
                            else
                                markerText.Bold();

                            row.RelativeItem()
                                .Column(itemCol =>
                                    itemCol.RenderRichBlocks(item.Blocks, style, indentLevel + 1)
                                );
                        });
                }
            });
    }
}
