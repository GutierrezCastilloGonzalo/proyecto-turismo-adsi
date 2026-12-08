using Catalog.Application.Services.Dtos;
using Catalog.Domain.Repositories;
using MediatR;
using Setup.Domain.Exceptions;

namespace Catalog.Application.Services.Queries;

public sealed record GetServiceByIdQuery(Guid Id) : IRequest<ServiceResponse>;

public sealed class GetServiceByIdQueryHandler(IServiceRepository services, ISender sender)
    : IRequestHandler<GetServiceByIdQuery, ServiceResponse>
{
    public async Task<ServiceResponse> Handle(GetServiceByIdQuery request, CancellationToken ct)
    {
        var entity = await services.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Servicio con Id '{request.Id}' no encontrado.");

        var names = await ServiceTranslationComposer.LoadAsync(sender, [entity.Id], ct);
        return entity.ToResponse().Compose(names);
    }
}
