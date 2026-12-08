using Catalog.Application.TourCategories.Dtos;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Domain.Pagination;

namespace Catalog.Application.TourCategories.Queries;

public sealed class GetTourCategoriesQuery
    : PagedRequest,
        IRequest<PagedResponse<TourCategoryResponse>>;

public sealed class GetTourCategoriesQueryValidator : AbstractValidator<GetTourCategoriesQuery>
{
    private static readonly string[] AllowedSort = ["name", "isActive", "createdAt"];

    public GetTourCategoriesQueryValidator()
    {
        RuleForEach(x => x.SortBy)
            .Must(value => AllowedSort.Contains(value, StringComparer.OrdinalIgnoreCase))
            .When(x => x.SortBy is { Count: > 0 })
            .WithMessage("El campo de ordenamiento no es válido.");
    }
}

public sealed class GetTourCategoriesQueryHandler(
    ITourCategoryRepository tourCategories,
    ISender sender,
    IValidator<GetTourCategoriesQuery> validator
) : IRequestHandler<GetTourCategoriesQuery, PagedResponse<TourCategoryResponse>>
{
    public async Task<PagedResponse<TourCategoryResponse>> Handle(
        GetTourCategoriesQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var page = await tourCategories.FindManyPagedAsync(
            request,
            TourCategoryResponseMapper.ToResponse,
            null,
            ct
        );

        if (page.Items.Count == 0)
            return page;

        // Segunda y última query: resuelve el texto de toda la página de una. Sin N+1.
        var names = await TourCategoryTranslationComposer.LoadAsync(
            sender,
            page.Items.Select(x => x.Id).ToList(),
            ct
        );

        page.Items = page.Items.Select(item => item.Compose(names)).ToList();
        return page;
    }
}
