using Documents.Abstractions;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Documents.Pdf;

/// <summary>
/// Base para un documento PDF. Pone la página, el tema, la cabecera con la marca y el pie con la
/// paginación; el contenido lo arma <see cref="Compose"/> con la API entera de QuestPDF.
/// </summary>
/// <remarks>
/// Un documento que necesite hasta la cabecera distinta implementa
/// <see cref="IDocumentRenderer{TData}"/> directo y se saltea esta clase. La librería no obliga a
/// pasar por acá.
/// </remarks>
public abstract class PdfRenderer<TData> : DocumentRenderer<TData>
{
    public sealed override ExportFormat Format => ExportFormat.Pdf;

    protected virtual PageSize PageSize => PageSizes.A4;

    protected virtual float MarginCentimetres => 1.6f;

    protected virtual float BaseFontSize => 9.5f;

    protected abstract string Title(TData data, DocumentContext context);

    protected virtual string? Subtitle(TData data, DocumentContext context) => null;

    protected abstract void Compose(IContainer content, TData data, DocumentContext context);

    protected virtual void ComposeHeader(IContainer container, TData data, DocumentContext context)
    {
        container.Column(column =>
            PdfKit.Header(column, Title(data, context), Subtitle(data, context), context)
        );
    }

    protected virtual void ComposeFooter(IContainer container, TData data, DocumentContext context)
    {
        PdfKit.Footer(container, context);
    }

    public override ValueTask RenderAsync(
        TData data,
        DocumentContext context,
        Stream output,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();
        PdfEngine.EnsureConfigured();

        var theme = context.Theme;

        Document
            .Create(container =>
                container.Page(page =>
                {
                    page.Size(PageSize);
                    page.Margin(MarginCentimetres, Unit.Centimetre);
                    page.DefaultTextStyle(style =>
                        style
                            .FontFamily(theme.FontFamily)
                            .FontSize(BaseFontSize)
                            .FontColor(theme.Palette.Text)
                    );

                    page.Header().Element(header => ComposeHeader(header, data, context));

                    page.Content()
                        .PaddingVertical(10)
                        .Element(content => Compose(content, data, context));

                    page.Footer().Element(footer => ComposeFooter(footer, data, context));
                })
            )
            .GeneratePdf(output);

        return ValueTask.CompletedTask;
    }
}
