using MediatR;
using Sales.Application.Customers.Dtos;
using Sales.Domain.Repositories;
using Setup.Domain.Exceptions;

namespace Sales.Application.Customers.Queries;

public sealed record GetCustomerByIdQuery(Guid Id) : IRequest<CustomerResponse>;

public sealed class GetCustomerByIdQueryHandler(ICustomerRepository customers)
    : IRequestHandler<GetCustomerByIdQuery, CustomerResponse>
{
    public async Task<CustomerResponse> Handle(GetCustomerByIdQuery request, CancellationToken ct)
    {
        var entity = await customers.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Cliente con Id '{request.Id}' no encontrado.");

        return entity.ToResponse();
    }
}
