using Catalog.Application.Destinations.Dtos;
using Catalog.Domain.Repositories;
using MediatR;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Destinations.Queries;

public sealed record GetDestinationByIdQuery(Guid Id) : IRequest<DestinationResponse>;

public sealed class GetDestinationByIdQueryHandler(
    IDestinationRepository destinations,
    ISender sender
) : IRequestHandler<GetDestinationByIdQuery, DestinationResponse>
{
    public async Task<DestinationResponse> Handle(
        GetDestinationByIdQuery request,
        CancellationToken ct
    )
    {
        var entity = await destinations.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Destino con Id '{request.Id}' no encontrado.");

        var names = await DestinationTranslationComposer.LoadAsync(sender, [entity.Id], ct);
        return entity.ToResponse().Compose(names);
    }
}
