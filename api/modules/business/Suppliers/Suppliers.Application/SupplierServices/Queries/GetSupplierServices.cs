using FluentValidation;
using MediatR;
using Setup.Domain.Exceptions;
using Suppliers.Application.SupplierServices.Dtos;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.SupplierServices.Queries;

public sealed record GetSupplierServicesQuery(Guid SupplierId)
    : IRequest<IReadOnlyList<SupplierServiceResponse>>;

public sealed class GetSupplierServicesQueryValidator : AbstractValidator<GetSupplierServicesQuery>
{
    public GetSupplierServicesQueryValidator()
    {
        RuleFor(x => x.SupplierId).NotEmpty();
    }
}

public sealed class GetSupplierServicesQueryHandler(
    ISupplierServiceRepository supplierServices,
    ISupplierRepository suppliers,
    ISender sender,
    IValidator<GetSupplierServicesQuery> validator
) : IRequestHandler<GetSupplierServicesQuery, IReadOnlyList<SupplierServiceResponse>>
{
    public async Task<IReadOnlyList<SupplierServiceResponse>> Handle(
        GetSupplierServicesQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var supplier = await suppliers.FindByIdUnfilteredAsync(request.SupplierId, ct);
        if (supplier is null)
            throw new NotFoundException($"Proveedor con Id '{request.SupplierId}' no encontrado.");

        var rows = await supplierServices.ListBySupplierIdAsync(request.SupplierId, ct);
        var names = await SupplierServiceTranslationComposer.LoadServiceNamesAsync(
            sender,
            rows.Select(x => x.ServiceId).ToList(),
            ct
        );

        return rows.Select(x =>
            {
                names.TryGetValue(x.ServiceId, out var name);
                return x.ToResponse().WithServiceName(name);
            })
            .ToList();
    }
}
