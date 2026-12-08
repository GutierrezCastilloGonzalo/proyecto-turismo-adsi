using System.Linq.Expressions;
using Catalog.Domain.Entities;
using Catalog.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Setup.Domain.Pagination;
using Setup.Infrastructure.Repositories;

namespace Catalog.Infrastructure.Repositories;

public sealed class CurrencyCatalogSyncRunRepository(DbContext context)
    : EntityRepository<CurrencyCatalogSyncRun>(context),
        ICurrencyCatalogSyncRunRepository
{
    protected override Expression<Func<CurrencyCatalogSyncRun, string?>>[] SearchProperties =>
        [e => e.SourceUrl];

    protected override Dictionary<
        string,
        Expression<Func<CurrencyCatalogSyncRun, object?>>
    > SortFields =>
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["startedAt"] = e => e.StartedAt,
            ["status"] = e => e.Status,
        };

    protected override string DefaultSortField => "startedAt";
    protected override SortDirection DefaultSortDirection => SortDirection.Desc;

    public Task<CurrencyCatalogSyncRun?> GetLatestAsync(CancellationToken ct = default) =>
        Context
            .Set<CurrencyCatalogSyncRun>()
            .IgnoreQueryFilters()
            .OrderByDescending(x => x.StartedAt)
            .FirstOrDefaultAsync(ct);
}
