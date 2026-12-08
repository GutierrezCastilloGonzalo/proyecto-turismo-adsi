using Documents.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Documents.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registra el exporter y el tema. Los formatos se suman aparte
    /// (<c>AddPdfDocuments</c>, <c>AddXlsxDocuments</c>, <c>AddCsvDocuments</c>) para no arrastrar
    /// QuestPDF ni ClosedXML a una app que no los use.
    /// </summary>
    public static IServiceCollection AddDocuments(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var section = configuration.GetSection(DocumentsOptions.SectionName);
        if (!section.Exists())
            section = configuration.GetSection(DocumentsOptions.LegacySectionName);

        services.AddOptions<DocumentsOptions>().Bind(section);

        services.TryAddSingleton<IDocumentThemeProvider, OptionsDocumentThemeProvider>();
        services.TryAddSingleton<IDocumentExporter, DocumentExporter>();

        return services;
    }

    /// <summary>
    /// Registra un documento. Lo llama la infraestructura del módulo dueño del documento, no esta
    /// librería: Cobranzas registra sus documentos, Ventas los suyos.
    /// </summary>
    public static IServiceCollection AddDocumentRenderer<TRenderer>(
        this IServiceCollection services
    )
        where TRenderer : class, IDocumentRenderer =>
        services.AddSingleton<IDocumentRenderer, TRenderer>();
}
