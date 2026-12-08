using Catalog.Application.Itineraries.Dtos;
using Catalog.Domain.Repositories;
using MediatR;

namespace Catalog.Application.Itineraries.Queries;

public sealed record GetItinerariesByTourQuery(Guid TourId) : IRequest<List<ItineraryResponse>>;

/// <summary>
/// No valida que el tour exista: un tour inexistente devuelve lista vacía, que es la misma
/// respuesta que un tour sin días y no filtra información.
/// </summary>
public sealed class GetItinerariesByTourQueryHandler(
    IItineraryRepository itineraries,
    ISender sender
) : IRequestHandler<GetItinerariesByTourQuery, List<ItineraryResponse>>
{
    public async Task<List<ItineraryResponse>> Handle(
        GetItinerariesByTourQuery request,
        CancellationToken ct
    )
    {
        var days = await itineraries.FindByTourAsync(request.TourId, ct);
        if (days.Count == 0)
            return [];

        var items = days.Select(x => x.ToResponse()).ToList();

        // Segunda y última query: resuelve el texto de todos los días de una. Sin N+1.
        var texts = await ItineraryTranslationComposer.LoadAsync(
            sender,
            items.Select(x => x.Id).ToList(),
            ct
        );

        return items.Select(item => item.Compose(texts)).ToList();
    }
}
