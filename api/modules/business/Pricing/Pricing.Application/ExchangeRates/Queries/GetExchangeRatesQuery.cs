using FluentValidation;
using MediatR;
using Pricing.Application.ExchangeRates.Dtos;
using Pricing.Domain.Repositories;
using Setup.Domain.Pagination;

namespace Pricing.Application.ExchangeRates.Queries;

public sealed class GetExchangeRatesQuery
    : PagedRequest,
        IRequest<PagedResponse<ExchangeRateResponse>>
{
    public Guid? BaseCurrencyId { get; init; }
    public Guid? TargetCurrencyId { get; init; }
    public string? BaseCurrency { get; init; }
    public string? TargetCurrency { get; init; }
    public DateOnly? FromRateDate { get; init; }
    public DateOnly? ToRateDate { get; init; }
}

public sealed class GetExchangeRatesQueryValidator : AbstractValidator<GetExchangeRatesQuery>
{
    private static readonly string[] AllowedSort =
    [
        "rateDate",
        "baseCurrency",
        "targetCurrency",
        "buyRate",
        "sellRate",
        "isActive",
        "createdAt",
    ];

    public GetExchangeRatesQueryValidator()
    {
        RuleForEach(x => x.SortBy)
            .Must(value => AllowedSort.Contains(value, StringComparer.OrdinalIgnoreCase))
            .When(x => x.SortBy is { Count: > 0 })
            .WithMessage("El campo de ordenamiento no es válido.");

        RuleFor(x => x.BaseCurrency)
            .Length(3)
            .When(x => !string.IsNullOrWhiteSpace(x.BaseCurrency))
            .WithMessage("La moneda base debe tener 3 caracteres.");

        RuleFor(x => x.TargetCurrency)
            .Length(3)
            .When(x => !string.IsNullOrWhiteSpace(x.TargetCurrency))
            .WithMessage("La moneda objetivo debe tener 3 caracteres.");
    }
}

public sealed class GetExchangeRatesQueryHandler(
    IExchangeRateRepository repository,
    IValidator<GetExchangeRatesQuery> validator
) : IRequestHandler<GetExchangeRatesQuery, PagedResponse<ExchangeRateResponse>>
{
    public async Task<PagedResponse<ExchangeRateResponse>> Handle(
        GetExchangeRatesQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var baseNormalized = request.BaseCurrency?.Trim().ToUpperInvariant();
        var targetNormalized = request.TargetCurrency?.Trim().ToUpperInvariant();

        return await repository.FindManyPagedAsync(
            request,
            ExchangeRateResponseMapper.ToResponse,
            filter: query =>
            {
                if (request.BaseCurrencyId.HasValue)
                    query = query.Where(x => x.BaseCurrencyId == request.BaseCurrencyId.Value);
                else if (!string.IsNullOrWhiteSpace(baseNormalized))
                    query = query.Where(x =>
                        x.BaseCurrency != null && x.BaseCurrency.Code == baseNormalized
                    );

                if (request.TargetCurrencyId.HasValue)
                    query = query.Where(x => x.TargetCurrencyId == request.TargetCurrencyId.Value);
                else if (!string.IsNullOrWhiteSpace(targetNormalized))
                    query = query.Where(x =>
                        x.TargetCurrency != null && x.TargetCurrency.Code == targetNormalized
                    );

                if (request.FromRateDate.HasValue)
                    query = query.Where(x => x.RateDate >= request.FromRateDate.Value);

                if (request.ToRateDate.HasValue)
                    query = query.Where(x => x.RateDate <= request.ToRateDate.Value);

                return query;
            },
            ct: ct
        );
    }
}
