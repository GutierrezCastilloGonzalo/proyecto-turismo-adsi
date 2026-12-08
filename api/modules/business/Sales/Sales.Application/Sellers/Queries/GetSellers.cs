using FluentValidation;
using MediatR;
using Sales.Application.Sellers.Dtos;
using Sales.Domain.Repositories;
using Setup.Domain.Pagination;

namespace Sales.Application.Sellers.Queries;

public sealed class GetSellersQuery : PagedRequest, IRequest<PagedResponse<SellerResponse>>;

public sealed class GetSellersQueryValidator : AbstractValidator<GetSellersQuery>
{
    private static readonly string[] AllowedSort = ["displayName", "isActive", "createdAt"];

    public GetSellersQueryValidator()
    {
        RuleForEach(x => x.SortBy)
            .Must(value => AllowedSort.Contains(value, StringComparer.OrdinalIgnoreCase))
            .When(x => x.SortBy is { Count: > 0 })
            .WithMessage("El campo de ordenamiento no es válido.");
    }
}

public sealed class GetSellersQueryHandler(
    ISellerRepository sellers,
    IValidator<GetSellersQuery> validator
) : IRequestHandler<GetSellersQuery, PagedResponse<SellerResponse>>
{
    public async Task<PagedResponse<SellerResponse>> Handle(
        GetSellersQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return await sellers.FindManyPagedAsync(request, x => x.ToResponse(), null, ct);
    }
}
