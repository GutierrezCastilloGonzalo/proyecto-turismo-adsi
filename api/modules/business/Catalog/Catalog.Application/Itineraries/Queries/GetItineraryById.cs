using Catalog.Application.Itineraries.Dtos;
using Catalog.Domain.Repositories;
using MediatR;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Itineraries.Queries;

public sealed record GetItineraryByIdQuery(Guid TourId, Guid Id) : IRequest<ItineraryResponse>;

public sealed class GetItineraryByIdQueryHandler(IItineraryRepository itineraries, ISender sender)
    : IRequestHandler<GetItineraryByIdQuery, ItineraryResponse>
{
    public async Task<ItineraryResponse> Handle(GetItineraryByIdQuery request, CancellationToken ct)
    {
        var entity = await itineraries.FindByIdUnfilteredAsync(request.Id, ct);

        // La pertenencia importa porque la ruta es anidada: pedir el día de otro tour por la URL
        // de éste tiene que dar 404, no devolverlo.
        if (entity is null || entity.TourId != request.TourId)
            throw new NotFoundException(
                $"Itinerario con Id '{request.Id}' no encontrado en el tour '{request.TourId}'."
            );

        var texts = await ItineraryTranslationComposer.LoadAsync(sender, [entity.Id], ct);
        return entity.ToResponse().Compose(texts);
    }
}
