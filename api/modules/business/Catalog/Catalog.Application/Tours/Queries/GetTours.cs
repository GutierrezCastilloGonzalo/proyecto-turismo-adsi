using Catalog.Application.Tours.Dtos;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Domain.Pagination;

namespace Catalog.Application.Tours.Queries;

public sealed class GetToursQuery : PagedRequest, IRequest<PagedResponse<TourResponse>>
{
    public int? Days { get; init; }
}

public sealed class GetToursQueryValidator : AbstractValidator<GetToursQuery>
{
    private static readonly string[] AllowedSort =
    [
        "name",
        "days",
        "nights",
        "isActive",
        "createdAt",
    ];

    public GetToursQueryValidator()
    {
        RuleForEach(x => x.SortBy)
            .Must(value => AllowedSort.Contains(value, StringComparer.OrdinalIgnoreCase))
            .When(x => x.SortBy is { Count: > 0 })
            .WithMessage("El campo de ordenamiento no es válido.");
    }
}

public sealed class GetToursQueryHandler(
    ITourRepository tours,
    ISender sender,
    IValidator<GetToursQuery> validator
) : IRequestHandler<GetToursQuery, PagedResponse<TourResponse>>
{
    public async Task<PagedResponse<TourResponse>> Handle(
        GetToursQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var page = await tours.FindManyPagedAsync(
            request,
            TourResponseMapper.ToResponse,
            query => request.Days.HasValue ? query.Where(x => x.Days == request.Days.Value) : query,
            ct
        );

        if (page.Items.Count == 0)
            return page;

        // Segunda y última query: resuelve el texto de toda la página de una. Sin N+1.
        var texts = await TourTranslationComposer.LoadAsync(
            sender,
            page.Items.Select(x => x.Id).ToList(),
            ct
        );

        page.Items = page.Items.Select(item => item.Compose(texts)).ToList();
        return page;
    }
}
