using Documents.Abstractions;
using Documents.Abstractions.Tabular;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Documents.Pdf;

/// <summary>El atajo tabular en PDF. Apaisado, que es lo que aguanta una grilla ancha.</summary>
public sealed class PdfTabularRenderer : PdfRenderer<TabularDocument>
{
    public override string Key => TabularDocument.RendererKey;

    protected override PageSize PageSize => PageSizes.A4.Landscape();

    protected override string FileBaseName(TabularDocument data, DocumentContext context) =>
        data.FileBaseName ?? DocumentText.Slug(data.Title, TabularDocument.RendererKey);

    protected override string Title(TabularDocument data, DocumentContext context) => data.Title;

    protected override string? Subtitle(TabularDocument data, DocumentContext context) =>
        data.Description;

    protected override void Compose(
        IContainer content,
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

        PdfKit.Table(content, data.Columns, data.Rows, scoped, data.EmptyMessage);
    }
}
