using Catalog.Application.Languages.Dtos;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Domain.Pagination;

namespace Catalog.Application.Languages.Queries;

public sealed class GetLanguagesQuery : PagedRequest, IRequest<PagedResponse<LanguageResponse>>;

public sealed class GetLanguagesQueryValidator : AbstractValidator<GetLanguagesQuery>
{
    private static readonly string[] AllowedSort =
    [
        "code",
        "name",
        "isDefault",
        "isActive",
        "createdAt",
    ];

    public GetLanguagesQueryValidator()
    {
        RuleForEach(x => x.SortBy)
            .Must(value => AllowedSort.Contains(value, StringComparer.OrdinalIgnoreCase))
            .When(x => x.SortBy is { Count: > 0 })
            .WithMessage("El campo de ordenamiento no es válido.");
    }
}

public sealed class GetLanguagesQueryHandler(
    ILanguageRepository languages,
    IValidator<GetLanguagesQuery> validator
) : IRequestHandler<GetLanguagesQuery, PagedResponse<LanguageResponse>>
{
    public async Task<PagedResponse<LanguageResponse>> Handle(
        GetLanguagesQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);
        return await languages.FindManyPagedAsync(
            request,
            LanguageResponseMapper.ToResponse,
            ct: ct
        );
    }
}
