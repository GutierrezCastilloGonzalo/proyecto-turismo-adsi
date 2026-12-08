using FluentValidation;
using MediatR;
using Setup.Domain.Pagination;
using Suppliers.Application.SupplierCategories.Dtos;
using Suppliers.Domain.Repositories;

namespace Suppliers.Application.SupplierCategories.Queries;

public sealed class GetSupplierCategoriesQuery
    : PagedRequest,
        IRequest<PagedResponse<SupplierCategoryResponse>>;

public sealed class GetSupplierCategoriesQueryValidator
    : AbstractValidator<GetSupplierCategoriesQuery>
{
    private static readonly string[] AllowedSort = ["name", "colorHex", "isActive", "createdAt"];

    public GetSupplierCategoriesQueryValidator()
    {
        RuleForEach(x => x.SortBy)
            .Must(value => AllowedSort.Contains(value, StringComparer.OrdinalIgnoreCase))
            .When(x => x.SortBy is { Count: > 0 })
            .WithMessage("El campo de ordenamiento no es válido.");
    }
}

public sealed class GetSupplierCategoriesQueryHandler(
    ISupplierCategoryRepository categories,
    IValidator<GetSupplierCategoriesQuery> validator
) : IRequestHandler<GetSupplierCategoriesQuery, PagedResponse<SupplierCategoryResponse>>
{
    public async Task<PagedResponse<SupplierCategoryResponse>> Handle(
        GetSupplierCategoriesQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return await categories.FindManyPagedAsync(
            request,
            SupplierCategoryResponseMapper.ToResponse,
            ct: ct
        );
    }
}
