using Documents.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Documents.Csv;

public static class DependencyInjection
{
    public static IServiceCollection AddCsvDocuments(this IServiceCollection services) =>
        services.AddDocumentRenderer<CsvTabularRenderer>();
}
