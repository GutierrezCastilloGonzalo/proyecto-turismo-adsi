using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Pricing.Application.ExchangeRates.Sync.Dtos.Mappers;
using Pricing.Application.ExchangeRates.Sync.Dtos.Responses;
using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;
using Setup.Domain.Pagination;

namespace Pricing.Application.ExchangeRates.Sync.Queries;

public sealed class GetExchangeRateSyncRunsQuery
    : PagedRequest,
        IRequest<PagedResponse<ExchangeRateSyncRunResponse>>
{
    public string? BaseCurrencyCode { get; set; }
    public string? TargetCurrencyCode { get; set; }
}

public sealed class GetExchangeRateSyncRunsQueryValidator
    : AbstractValidator<GetExchangeRateSyncRunsQuery>;

public sealed class GetExchangeRateSyncRunsQueryHandler(
    IExchangeRateSyncRunRepository runs,
    ICurrencyRepository currencies,
    IValidator<GetExchangeRateSyncRunsQuery> validator
) : IRequestHandler<GetExchangeRateSyncRunsQuery, PagedResponse<ExchangeRateSyncRunResponse>>
{
    public async Task<PagedResponse<ExchangeRateSyncRunResponse>> Handle(
        GetExchangeRateSyncRunsQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        Guid? baseCurrencyId = null;
        Guid? targetCurrencyId = null;

        if (request.BaseCurrencyCode is not null && request.TargetCurrencyCode is not null)
        {
            var baseCurrency = await currencies.GetByCodeAsync(request.BaseCurrencyCode, ct);
            var targetCurrency = await currencies.GetByCodeAsync(request.TargetCurrencyCode, ct);
            baseCurrencyId = baseCurrency?.Id;
            targetCurrencyId = targetCurrency?.Id;
        }

        return await runs.FindManyPagedAsync(
            request,
            RunResponseMapper,
            baseCurrencyId is { } baseId && targetCurrencyId is { } targetId
                ? query =>
                    query.Where(x => x.BaseCurrencyId == baseId && x.TargetCurrencyId == targetId)
                : null,
            ct
        );
    }

    private static ExchangeRateSyncRunResponse RunResponseMapper(ExchangeRateSyncRun entity) =>
        entity.ToResponse();
}
