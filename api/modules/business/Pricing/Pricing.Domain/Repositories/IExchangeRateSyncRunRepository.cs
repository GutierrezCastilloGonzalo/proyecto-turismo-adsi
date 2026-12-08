using Pricing.Domain.Entities;
using Setup.Domain.Repositories;

namespace Pricing.Domain.Repositories;

public interface IExchangeRateSyncRunRepository : IEntityRepository<ExchangeRateSyncRun>
{
    Task<ExchangeRateSyncRun?> GetLatestAsync(
        Guid? baseCurrencyId = null,
        Guid? targetCurrencyId = null,
        CancellationToken ct = default
    );

    Task<ExchangeRateSyncRun?> GetLatestAppliedAsync(
        Guid baseCurrencyId,
        Guid targetCurrencyId,
        CancellationToken ct = default
    );
}
