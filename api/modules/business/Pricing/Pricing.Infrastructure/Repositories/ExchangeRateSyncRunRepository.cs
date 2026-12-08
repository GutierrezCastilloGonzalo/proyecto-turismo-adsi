using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Pricing.Domain.Entities;
using Pricing.Domain.Repositories;
using Setup.Domain.Pagination;
using Setup.Domain.Sync;
using Setup.Infrastructure.Repositories;

namespace Pricing.Infrastructure.Repositories;

public sealed class ExchangeRateSyncRunRepository(DbContext context)
    : EntityRepository<ExchangeRateSyncRun>(context),
        IExchangeRateSyncRunRepository
{
    protected override Expression<Func<ExchangeRateSyncRun, string?>>[] SearchProperties =>
        [e => e.SourceUrl];

    protected override Dictionary<
        string,
        Expression<Func<ExchangeRateSyncRun, object?>>
    > SortFields =>
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["startedAt"] = e => e.StartedAt,
            ["status"] = e => e.Status,
        };

    protected override string DefaultSortField => "startedAt";
    protected override SortDirection DefaultSortDirection => SortDirection.Desc;

    public Task<ExchangeRateSyncRun?> GetLatestAsync(
        Guid? baseCurrencyId = null,
        Guid? targetCurrencyId = null,
        CancellationToken ct = default
    )
    {
        var query = Context.Set<ExchangeRateSyncRun>().IgnoreQueryFilters();

        if (baseCurrencyId is { } baseId && targetCurrencyId is { } targetId)
            query = query.Where(x => x.BaseCurrencyId == baseId && x.TargetCurrencyId == targetId);

        return query.OrderByDescending(x => x.StartedAt).FirstOrDefaultAsync(ct);
    }

    public Task<ExchangeRateSyncRun?> GetLatestAppliedAsync(
        Guid baseCurrencyId,
        Guid targetCurrencyId,
        CancellationToken ct = default
    ) =>
        Context
            .Set<ExchangeRateSyncRun>()
            .IgnoreQueryFilters()
            .Where(x =>
                x.Status == SyncRunStatus.Applied
                && x.BaseCurrencyId == baseCurrencyId
                && x.TargetCurrencyId == targetCurrencyId
            )
            .OrderByDescending(x => x.ToDate)
            .FirstOrDefaultAsync(ct);
}
