using Catalog.Application.Recommendations.Dtos;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Domain.Pagination;

namespace Catalog.Application.Recommendations.Queries;

public sealed class GetRecommendationsQuery
    : PagedRequest,
        IRequest<PagedResponse<RecommendationResponse>>;

public sealed class GetRecommendationsQueryValidator : AbstractValidator<GetRecommendationsQuery>
{
    private static readonly string[] AllowedSort = ["name", "isActive", "createdAt"];

    public GetRecommendationsQueryValidator()
    {
        RuleForEach(x => x.SortBy)
            .Must(value => AllowedSort.Contains(value, StringComparer.OrdinalIgnoreCase))
            .When(x => x.SortBy is { Count: > 0 })
            .WithMessage("El campo de ordenamiento no es válido.");
    }
}

public sealed class GetRecommendationsQueryHandler(
    IRecommendationRepository recommendations,
    ISender sender,
    IValidator<GetRecommendationsQuery> validator
) : IRequestHandler<GetRecommendationsQuery, PagedResponse<RecommendationResponse>>
{
    public async Task<PagedResponse<RecommendationResponse>> Handle(
        GetRecommendationsQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var page = await recommendations.FindManyPagedAsync(
            request,
            RecommendationResponseMapper.ToResponse,
            null,
            ct
        );

        if (page.Items.Count == 0)
            return page;

        // Segunda y última query: resuelve el texto de toda la página de una. Sin N+1.
        var names = await RecommendationTranslationComposer.LoadAsync(
            sender,
            page.Items.Select(x => x.Id).ToList(),
            ct
        );

        page.Items = page.Items.Select(item => item.Compose(names)).ToList();
        return page;
    }
}
