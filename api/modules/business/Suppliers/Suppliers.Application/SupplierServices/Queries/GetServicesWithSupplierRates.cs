using Catalog.Application.Services.Dtos;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Domain.Pagination;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.SupplierServices.Queries;

/// <summary>
/// Servicios que al menos un proveedor ya factura (fila en suppliers.supplier_services): son los
/// únicos que tiene sentido ofrecer al cargar un costo de itinerario con proveedor.
/// </summary>
public sealed class GetServicesWithSupplierRatesQuery
    : PagedRequest,
        IRequest<PagedResponse<ServiceResponse>>;

public sealed class GetServicesWithSupplierRatesQueryValidator
    : AbstractValidator<GetServicesWithSupplierRatesQuery>
{
    private static readonly string[] AllowedSort = ["name", "isActive", "createdAt"];

    public GetServicesWithSupplierRatesQueryValidator()
    {
        RuleForEach(x => x.SortBy)
            .Must(value => AllowedSort.Contains(value, StringComparer.OrdinalIgnoreCase))
            .When(x => x.SortBy is { Count: > 0 })
            .WithMessage("El campo de ordenamiento no es válido.");
    }
}

public sealed class GetServicesWithSupplierRatesQueryHandler(
    IServiceRepository services,
    ISupplierServiceRepository supplierServices,
    ISender sender,
    IValidator<GetServicesWithSupplierRatesQuery> validator
) : IRequestHandler<GetServicesWithSupplierRatesQuery, PagedResponse<ServiceResponse>>
{
    public async Task<PagedResponse<ServiceResponse>> Handle(
        GetServicesWithSupplierRatesQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var serviceIds = await supplierServices.ListDistinctServiceIdsAsync(ct);

        var page = await services.FindManyPagedAsync(
            request,
            ServiceResponseMapper.ToResponse,
            query => query.Where(s => serviceIds.Contains(s.Id)),
            ct
        );

        if (page.Items.Count == 0)
            return page;

        // Segunda y última query: resuelve el texto de toda la página de una. Sin N+1.
        var names = await ServiceTranslationComposer.LoadAsync(
            sender,
            page.Items.Select(x => x.Id).ToList(),
            ct
        );

        page.Items = page.Items.Select(item => item.Compose(names)).ToList();
        return page;
    }
}
