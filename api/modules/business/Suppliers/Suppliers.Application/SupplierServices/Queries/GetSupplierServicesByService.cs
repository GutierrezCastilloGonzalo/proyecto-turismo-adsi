using FluentValidation;
using MediatR;
using Suppliers.Application.SupplierServices.Dtos;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.SupplierServices.Queries;

public sealed record GetSupplierServicesByServiceQuery(Guid ServiceId)
    : IRequest<IReadOnlyList<SupplierServiceResponse>>;

public sealed class GetSupplierServicesByServiceQueryValidator
    : AbstractValidator<GetSupplierServicesByServiceQuery>
{
    public GetSupplierServicesByServiceQueryValidator()
    {
        RuleFor(x => x.ServiceId).NotEmpty();
    }
}

public sealed class GetSupplierServicesByServiceQueryHandler(
    ISupplierServiceRepository supplierServices,
    ISender sender,
    IValidator<GetSupplierServicesByServiceQuery> validator
) : IRequestHandler<GetSupplierServicesByServiceQuery, IReadOnlyList<SupplierServiceResponse>>
{
    public async Task<IReadOnlyList<SupplierServiceResponse>> Handle(
        GetSupplierServicesByServiceQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var rows = await supplierServices.ListByServiceIdAsync(request.ServiceId, ct);
        var names = await SupplierServiceTranslationComposer.LoadServiceNamesAsync(
            sender,
            [request.ServiceId],
            ct
        );
        names.TryGetValue(request.ServiceId, out var serviceName);

        return rows.Select(x => x.ToResponse().WithServiceName(serviceName)).ToList();
    }
}
