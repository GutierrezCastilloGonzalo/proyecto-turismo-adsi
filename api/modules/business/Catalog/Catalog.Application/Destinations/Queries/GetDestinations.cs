using Catalog.Application.Destinations.Dtos;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Domain.Pagination;

namespace Catalog.Application.Destinations.Queries;

public sealed class GetDestinationsQuery
    : PagedRequest,
        IRequest<PagedResponse<DestinationResponse>>;

public sealed class GetDestinationsQueryValidator : AbstractValidator<GetDestinationsQuery>
{
    private static readonly string[] AllowedSort = ["name", "isActive", "createdAt"];

    public GetDestinationsQueryValidator()
    {
        RuleForEach(x => x.SortBy)
            .Must(value => AllowedSort.Contains(value, StringComparer.OrdinalIgnoreCase))
            .When(x => x.SortBy is { Count: > 0 })
            .WithMessage("El campo de ordenamiento no es válido.");
    }
}

public sealed class GetDestinationsQueryHandler(
    IDestinationRepository destinations,
    ISender sender,
    IValidator<GetDestinationsQuery> validator
) : IRequestHandler<GetDestinationsQuery, PagedResponse<DestinationResponse>>
{
    public async Task<PagedResponse<DestinationResponse>> Handle(
        GetDestinationsQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var page = await destinations.FindManyPagedAsync(
            request,
            DestinationResponseMapper.ToResponse,
            null,
            ct
        );

        if (page.Items.Count == 0)
            return page;

        // Segunda y última query: resuelve el texto de toda la página de una. Sin N+1.
        var names = await DestinationTranslationComposer.LoadAsync(
            sender,
            page.Items.Select(x => x.Id).ToList(),
            ct
        );

        page.Items = page.Items.Select(item => item.Compose(names)).ToList();
        return page;
    }
}
