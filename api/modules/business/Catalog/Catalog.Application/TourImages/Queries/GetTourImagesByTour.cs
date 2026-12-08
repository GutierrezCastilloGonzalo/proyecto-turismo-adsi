using Catalog.Application.TourImages.Dtos;
using Catalog.Domain.Repositories;
using MediatR;

namespace Catalog.Application.TourImages.Queries;

public sealed record GetTourImagesByTourQuery(Guid TourId) : IRequest<List<TourImageResponse>>;

/// <summary>
/// No valida que el tour exista: un tour inexistente devuelve lista vacía, que es la misma respuesta
/// que un tour sin imágenes y no filtra información.
/// </summary>
public sealed class GetTourImagesByTourQueryHandler(ITourImageRepository images, ISender sender)
    : IRequestHandler<GetTourImagesByTourQuery, List<TourImageResponse>>
{
    public async Task<List<TourImageResponse>> Handle(
        GetTourImagesByTourQuery request,
        CancellationToken ct
    )
    {
        var entities = await images.FindByTourAsync(request.TourId, ct);
        if (entities.Count == 0)
            return [];

        var items = entities.Select(x => x.ToResponse()).ToList();

        // Segunda y última query: resuelve el alt de todas las imágenes de una. Sin N+1.
        var texts = await TourImageTranslationComposer.LoadAsync(
            sender,
            items.Select(x => x.Id).ToList(),
            ct
        );

        return items.Select(item => item.Compose(texts)).ToList();
    }
}
