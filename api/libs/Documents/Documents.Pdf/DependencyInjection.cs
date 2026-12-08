using Documents.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Documents.Pdf;

public static class DependencyInjection
{
    public static IServiceCollection AddPdfDocuments(this IServiceCollection services)
    {
        // La licencia se fija al arrancar, no en la primera descarga.
        PdfEngine.EnsureConfigured();
        return services.AddDocumentRenderer<PdfTabularRenderer>();
    }
}
