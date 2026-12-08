using MediatR;
using Setup.Domain.Exceptions;
using Suppliers.Application.SupplierCategories.Dtos;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.SupplierCategories.Queries;

public sealed record GetSupplierCategoryByIdQuery(Guid Id) : IRequest<SupplierCategoryResponse>;

public sealed class GetSupplierCategoryByIdQueryHandler(ISupplierCategoryRepository categories)
    : IRequestHandler<GetSupplierCategoryByIdQuery, SupplierCategoryResponse>
{
    public async Task<SupplierCategoryResponse> Handle(
        GetSupplierCategoryByIdQuery request,
        CancellationToken ct
    )
    {
        var entity = await categories.FindByIdUnfilteredAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Categoría con Id '{request.Id}' no encontrada.");

        return entity.ToResponse();
    }
}
