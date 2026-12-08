using FluentValidation;
using MediatR;
using Setup.Domain.Pagination;
using Suppliers.Application.Suppliers.Dtos;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.Suppliers.Queries;

public sealed class GetSuppliersQuery : PagedRequest, IRequest<PagedResponse<SupplierResponse>>
{
    public Guid? CategoryId { get; init; }
}

public sealed class GetSuppliersQueryValidator : AbstractValidator<GetSuppliersQuery>
{
    private static readonly string[] AllowedSort =
    [
        "businessName",
        "categoryName",
        "isActive",
        "createdAt",
    ];

    public GetSuppliersQueryValidator()
    {
        RuleForEach(x => x.SortBy)
            .Must(value => AllowedSort.Contains(value, StringComparer.OrdinalIgnoreCase))
            .When(x => x.SortBy is { Count: > 0 })
            .WithMessage("El campo de ordenamiento no es válido.");
    }
}

public sealed class GetSuppliersQueryHandler(
    ISupplierRepository suppliers,
    IValidator<GetSuppliersQuery> validator
) : IRequestHandler<GetSuppliersQuery, PagedResponse<SupplierResponse>>
{
    public async Task<PagedResponse<SupplierResponse>> Handle(
        GetSuppliersQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return await suppliers.FindManyPagedAsync(
            request,
            x => x.ToResponse(),
            query =>
                request.CategoryId.HasValue
                    ? query.Where(x => x.CategoryId == request.CategoryId.Value)
                    : query,
            ct
        );
    }
}
