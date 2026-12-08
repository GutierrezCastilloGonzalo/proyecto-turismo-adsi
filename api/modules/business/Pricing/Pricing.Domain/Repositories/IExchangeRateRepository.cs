using Pricing.Domain.Entities;
using Setup.Domain.Repositories;

namespace Pricing.Domain.Repositories;

public interface IExchangeRateRepository : IEntityRepository<ExchangeRate>
{
    Task<ExchangeRate?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task<ExchangeRate?> GetByDateAndPairAsync(
        DateOnly rateDate,
        Guid baseCurrencyId,
        Guid targetCurrencyId,
        CancellationToken ct = default
    );

    Task<ExchangeRate?> GetLatestAsync(
        Guid? baseCurrencyId = null,
        Guid? targetCurrencyId = null,
        string? baseCurrencyCode = null,
        string? targetCurrencyCode = null,
        DateOnly? upToDate = null,
        CancellationToken ct = default
    );

    Task<bool> ExistsAsync(
        DateOnly rateDate,
        Guid baseCurrencyId,
        Guid targetCurrencyId,
        Guid? excludeId = null,
        CancellationToken ct = default
    );
}
