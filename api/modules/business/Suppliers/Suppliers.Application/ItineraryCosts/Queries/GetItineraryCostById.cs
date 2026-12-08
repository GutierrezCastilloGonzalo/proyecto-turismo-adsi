using MediatR;
using Setup.Domain.Exceptions;
using Suppliers.Application.ItineraryCosts.Dtos;
using Suppliers.Application.SupplierServices.Dtos;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.ItineraryCosts.Queries;

public sealed record GetItineraryCostByIdQuery(Guid Id) : IRequest<ItineraryCostResponse>;

public sealed class GetItineraryCostByIdQueryHandler(
    IItineraryCostRepository itineraryCosts,
    ISender sender
) : IRequestHandler<GetItineraryCostByIdQuery, ItineraryCostResponse>
{
    public async Task<ItineraryCostResponse> Handle(
        GetItineraryCostByIdQuery request,
        CancellationToken ct
    )
    {
        var entity = await itineraryCosts.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException(
                $"Costo de itinerario con Id '{request.Id}' no encontrado."
            );

        var names = await SupplierServiceTranslationComposer.LoadServiceNamesAsync(
            sender,
            [entity.ServiceId],
            ct
        );
        names.TryGetValue(entity.ServiceId, out var serviceName);

        return entity.ToResponse().WithServiceName(serviceName);
    }
}
