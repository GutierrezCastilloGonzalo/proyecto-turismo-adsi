using Catalog.Application.Services.Dtos;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Domain.Pagination;

namespace Catalog.Application.Services.Queries;

public sealed class GetServicesQuery : PagedRequest, IRequest<PagedResponse<ServiceResponse>>;

public sealed class GetServicesQueryValidator : AbstractValidator<GetServicesQuery>
{
    private static readonly string[] AllowedSort = ["name", "isActive", "createdAt"];

    public GetServicesQueryValidator()
    {
        RuleForEach(x => x.SortBy)
            .Must(value => AllowedSort.Contains(value, StringComparer.OrdinalIgnoreCase))
            .When(x => x.SortBy is { Count: > 0 })
            .WithMessage("El campo de ordenamiento no es válido.");
    }
}

public sealed class GetServicesQueryHandler(
    IServiceRepository services,
    ISender sender,
    IValidator<GetServicesQuery> validator
) : IRequestHandler<GetServicesQuery, PagedResponse<ServiceResponse>>
{
    public async Task<PagedResponse<ServiceResponse>> Handle(
        GetServicesQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var page = await services.FindManyPagedAsync(
            request,
            ServiceResponseMapper.ToResponse,
            null,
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
