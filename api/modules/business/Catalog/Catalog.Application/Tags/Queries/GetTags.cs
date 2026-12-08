using Catalog.Application.Tags.Dtos;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Domain.Pagination;

namespace Catalog.Application.Tags.Queries;

public sealed class GetTagsQuery : PagedRequest, IRequest<PagedResponse<TagResponse>>;

public sealed class GetTagsQueryValidator : AbstractValidator<GetTagsQuery>
{
    private static readonly string[] AllowedSort = ["name", "isActive", "createdAt"];

    public GetTagsQueryValidator()
    {
        RuleForEach(x => x.SortBy)
            .Must(value => AllowedSort.Contains(value, StringComparer.OrdinalIgnoreCase))
            .When(x => x.SortBy is { Count: > 0 })
            .WithMessage("El campo de ordenamiento no es válido.");
    }
}

public sealed class GetTagsQueryHandler(
    ITagRepository tags,
    ISender sender,
    IValidator<GetTagsQuery> validator
) : IRequestHandler<GetTagsQuery, PagedResponse<TagResponse>>
{
    public async Task<PagedResponse<TagResponse>> Handle(GetTagsQuery request, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var page = await tags.FindManyPagedAsync(request, TagResponseMapper.ToResponse, null, ct);

        if (page.Items.Count == 0)
            return page;

        // Segunda y última query: resuelve el texto de toda la página de una. Sin N+1.
        var names = await TagTranslationComposer.LoadAsync(
            sender,
            page.Items.Select(x => x.Id).ToList(),
            ct
        );

        page.Items = page.Items.Select(item => item.Compose(names)).ToList();
        return page;
    }
}
