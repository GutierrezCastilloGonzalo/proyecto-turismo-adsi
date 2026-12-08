using System.Globalization;
using Catalog.Application.Services.Dtos;
using Catalog.Application.TourServices.Dtos;
using Catalog.Domain.Repositories;
using MediatR;

namespace Catalog.Application.TourServices.Queries;

public sealed record GetTourServicesQuery(Guid TourId) : IRequest<List<TourServiceResponse>>;

/// <summary>
/// No valida que el tour exista: un tour inexistente devuelve lista vacía, que es la misma
/// respuesta que un tour sin vínculos y no filtra información.
/// </summary>
public sealed class GetTourServicesQueryHandler(ITourServiceRepository links, ISender sender)
    : IRequestHandler<GetTourServicesQuery, List<TourServiceResponse>>
{
    // Pinneado en vez de StringComparer.CurrentCulture: sin middleware de request-localization,
    // CurrentCulture es la del proceso host, que difiere entre dev, CI y producción. El resto del
    // módulo ordena en ordinal; acá hace falta collation real para que los nombres en español
    // ordenen bien, así que se fija explícitamente en vez de dejarlo al azar del host.
    private static readonly StringComparer NameComparer = StringComparer.Create(
        CultureInfo.GetCultureInfo("es"),
        ignoreCase: true
    );

    public async Task<List<TourServiceResponse>> Handle(
        GetTourServicesQuery request,
        CancellationToken ct
    )
    {
        var rows = await links.FindByTourAsync(request.TourId, ct);
        if (rows.Count == 0)
            return [];

        // Segunda y última query: el nombre de todo el lote de una. Sin N+1.
        var names = await ServiceTranslationComposer.LoadAsync(
            sender,
            rows.Select(x => x.ServiceId).ToList(),
            ct
        );

        return rows.Select(row => new TourServiceResponse(
                row.ServiceId,
                names.TryGetValue(row.ServiceId, out var name) ? name : null,
                row.IsIncluded,
                row.SortOrder,
                row.IsOptional
            ))
            // Primero el orden definido por el operador; a igual orden, por nombre. Los sin
            // traducción van al final: un null que ordena antes que todo pondría los datos
            // rotos arriba. (Un vínculo no tiene otro orden propio: (TourId, ServiceId)
            // ordenaría por Guid, que para quien mira la pantalla es azar.)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Name is null)
            .ThenBy(x => x.Name, NameComparer)
            .ToList();
    }
}
