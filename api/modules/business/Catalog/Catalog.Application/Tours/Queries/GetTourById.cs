using Catalog.Application.Tours.Dtos;
using Catalog.Domain.Repositories;
using MediatR;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Tours.Queries;

public sealed record GetTourByIdQuery(Guid Id) : IRequest<TourResponse>;

public sealed class GetTourByIdQueryHandler(ITourRepository tours, ISender sender)
    : IRequestHandler<GetTourByIdQuery, TourResponse>
{
    public async Task<TourResponse> Handle(GetTourByIdQuery request, CancellationToken ct)
    {
        var entity = await tours.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Tour con Id '{request.Id}' no encontrado.");

        var texts = await TourTranslationComposer.LoadAsync(sender, [entity.Id], ct);
        return entity.ToResponse().Compose(texts);
    }
}
