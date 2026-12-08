using MediatR;
using Setup.Domain.Exceptions;
using Suppliers.Application.Suppliers.Dtos;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.Suppliers.Queries;

public sealed record GetSupplierByIdQuery(Guid Id) : IRequest<SupplierResponse>;

public sealed class GetSupplierByIdQueryHandler(ISupplierRepository suppliers)
    : IRequestHandler<GetSupplierByIdQuery, SupplierResponse>
{
    public async Task<SupplierResponse> Handle(GetSupplierByIdQuery request, CancellationToken ct)
    {
        var entity = await suppliers.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Proveedor con Id '{request.Id}' no encontrado.");

        return entity.ToResponse();
    }
}
