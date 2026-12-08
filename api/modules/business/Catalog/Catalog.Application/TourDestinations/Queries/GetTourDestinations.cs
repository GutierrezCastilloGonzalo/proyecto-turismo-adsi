using System.Globalization;
using Catalog.Application.Destinations.Dtos;
using Catalog.Application.TourDestinations.Dtos;
using Catalog.Domain.Repositories;
using MediatR;

namespace Catalog.Application.TourDestinations.Queries;

public sealed record GetTourDestinationsQuery(Guid TourId)
    : IRequest<List<TourDestinationResponse>>;

/// <summary>
/// No valida que el tour exista: un tour inexistente devuelve lista vacía, que es la misma
/// respuesta que un tour sin vínculos y no filtra información.
/// </summary>
public sealed class GetTourDestinationsQueryHandler(
    ITourDestinationLinkRepository links,
    ISender sender
) : IRequestHandler<GetTourDestinationsQuery, List<TourDestinationResponse>>
{
    // Pinneado en vez de StringComparer.CurrentCulture: sin middleware de request-localization,
    // CurrentCulture es la del proceso host, que difiere entre dev, CI y producción. El resto del
    // módulo ordena en ordinal; acá hace falta collation real para que los nombres en español
    // ordenen bien, así que se fija explícitamente en vez de dejarlo al azar del host.
    private static readonly StringComparer NameComparer = StringComparer.Create(
        CultureInfo.GetCultureInfo("es"),
        ignoreCase: true
    );

    public async Task<List<TourDestinationResponse>> Handle(
        GetTourDestinationsQuery request,
        CancellationToken ct
    )
    {
        var rows = await links.FindByTourAsync(request.TourId, ct);
        if (rows.Count == 0)
            return [];

        // Segunda y última query: el nombre de todo el lote de una. Sin N+1.
        var names = await DestinationTranslationComposer.LoadAsync(
            sender,
            rows.Select(x => x.DestinationId).ToList(),
            ct
        );

        return rows.Select(row => new TourDestinationResponse(
                row.DestinationId,
                names.TryGetValue(row.DestinationId, out var name) ? name : null
            ))
            // Los sin traducción al final: un null que ordena antes que todo pondría los datos
            // rotos arriba de la lista.
            .OrderBy(x => x.Name is null)
            .ThenBy(x => x.Name, NameComparer)
            .ToList();
    }
}
