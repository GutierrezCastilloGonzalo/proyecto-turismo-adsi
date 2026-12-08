using Catalog.Domain.Repositories;
using MediatR;
using Pricing.Application.ExchangeRates.Sync.Dtos.Mappers;
using Pricing.Application.ExchangeRates.Sync.Dtos.Responses;
using Pricing.Domain.Repositories;

namespace Pricing.Application.ExchangeRates.Sync.Queries;

public sealed record GetExchangeRateSyncStatusQuery(
    string? BaseCurrencyCode = null,
    string? TargetCurrencyCode = null
) : IRequest<ExchangeRateSyncRunResponse?>;

public sealed class GetExchangeRateSyncStatusQueryHandler(
    IExchangeRateSyncRunRepository runs,
    ICurrencyRepository currencies
) : IRequestHandler<GetExchangeRateSyncStatusQuery, ExchangeRateSyncRunResponse?>
{
    public async Task<ExchangeRateSyncRunResponse?> Handle(
        GetExchangeRateSyncStatusQuery request,
        CancellationToken ct
    )
    {
        Guid? baseCurrencyId = null;
        Guid? targetCurrencyId = null;

        if (request.BaseCurrencyCode is not null && request.TargetCurrencyCode is not null)
        {
            var baseCurrency = await currencies.GetByCodeAsync(request.BaseCurrencyCode, ct);
            var targetCurrency = await currencies.GetByCodeAsync(request.TargetCurrencyCode, ct);
            baseCurrencyId = baseCurrency?.Id;
            targetCurrencyId = targetCurrency?.Id;
        }

        var run = await runs.GetLatestAsync(baseCurrencyId, targetCurrencyId, ct);
        return run?.ToResponse();
    }
}
