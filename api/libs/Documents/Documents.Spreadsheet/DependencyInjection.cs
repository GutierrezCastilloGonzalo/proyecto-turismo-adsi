using Documents.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Documents.Spreadsheet;

public static class DependencyInjection
{
    public static IServiceCollection AddXlsxDocuments(this IServiceCollection services) =>
        services.AddDocumentRenderer<XlsxTabularRenderer>();
}
