using FluentValidation;
using MediatR;
using Sales.Application.Customers.Dtos;
using Sales.Domain.Repositories;
using Setup.Domain.Pagination;

namespace Sales.Application.Customers.Queries;

public sealed class GetCustomersQuery : PagedRequest, IRequest<PagedResponse<CustomerResponse>>
{
    public Guid? LanguageId { get; init; }
}

public sealed class GetCustomersQueryValidator : AbstractValidator<GetCustomersQuery>
{
    private static readonly string[] AllowedSort = ["displayName", "isActive", "createdAt"];

    public GetCustomersQueryValidator()
    {
        RuleForEach(x => x.SortBy)
            .Must(value => AllowedSort.Contains(value, StringComparer.OrdinalIgnoreCase))
            .When(x => x.SortBy is { Count: > 0 })
            .WithMessage("El campo de ordenamiento no es válido.");
    }
}

public sealed class GetCustomersQueryHandler(
    ICustomerRepository customers,
    IValidator<GetCustomersQuery> validator
) : IRequestHandler<GetCustomersQuery, PagedResponse<CustomerResponse>>
{
    public async Task<PagedResponse<CustomerResponse>> Handle(
        GetCustomersQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return await customers.FindManyPagedAsync(
            request,
            x => x.ToResponse(),
            query =>
                request.LanguageId.HasValue
                    ? query.Where(x => x.LanguageId == request.LanguageId.Value)
                    : query,
            ct
        );
    }
}
