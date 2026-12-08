using MediatR;
using Sales.Application.Sellers.Dtos;
using Sales.Domain.Repositories;
using Setup.Domain.Exceptions;

namespace Sales.Application.Sellers.Queries;

public sealed record GetSellerByIdQuery(Guid Id) : IRequest<SellerResponse>;

public sealed class GetSellerByIdQueryHandler(ISellerRepository sellers)
    : IRequestHandler<GetSellerByIdQuery, SellerResponse>
{
    public async Task<SellerResponse> Handle(GetSellerByIdQuery request, CancellationToken ct)
    {
        var entity = await sellers.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Asesor con Id '{request.Id}' no encontrado.");

        return entity.ToResponse();
    }
}
