using Catalog.Application.Currencies.Dtos;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Setup.Domain.Pagination;

namespace Catalog.Application.Currencies.Queries;

public sealed class GetCurrenciesQuery : PagedRequest, IRequest<PagedResponse<CurrencyResponse>>;

public sealed class GetCurrenciesQueryValidator : AbstractValidator<GetCurrenciesQuery>
{
    private static readonly string[] AllowedSort =
    [
        "code",
        "officialName",
        "symbol",
        "isActive",
        "isSalesEnabled",
        "needsReview",
        "createdAt",
    ];

    public GetCurrenciesQueryValidator()
    {
        RuleForEach(x => x.SortBy)
            .Must(value => AllowedSort.Contains(value, StringComparer.OrdinalIgnoreCase))
            .When(x => x.SortBy is { Count: > 0 })
            .WithMessage("El campo de ordenamiento no es válido.");
    }
}

public sealed class GetCurrenciesQueryHandler(
    ICurrencyRepository currencies,
    ISender sender,
    IValidator<GetCurrenciesQuery> validator
) : IRequestHandler<GetCurrenciesQuery, PagedResponse<CurrencyResponse>>
{
    public async Task<PagedResponse<CurrencyResponse>> Handle(
        GetCurrenciesQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var page = await currencies.FindManyPagedAsync(
            request,
            CurrencyResponseMapper.ToResponse,
            ct: ct
        );

        if (page.Items.Count == 0)
            return page;

        var names = await CurrencyTranslationComposer.LoadAsync(
            sender,
            page.Items.Select(x => x.Id).ToList(),
            ct
        );

        page.Items = page.Items.Select(item => item.Compose(names)).ToList();
        return page;
    }
}
