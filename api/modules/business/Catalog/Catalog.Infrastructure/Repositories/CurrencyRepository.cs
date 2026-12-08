using System.Linq.Expressions;
using Catalog.Domain.Entities;
using Catalog.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Setup.Domain.Pagination;
using Setup.Infrastructure.Repositories;

namespace Catalog.Infrastructure.Repositories;

public sealed class CurrencyRepository(DbContext context)
    : EntityRepository<Currency>(context),
        ICurrencyRepository
{
    // El nombre editable por admin vive en i18n.entity_translations, no acá — no es buscable/ordenable
    // server-side por esta vía (mismo límite que Service/Recommendation).
    protected override Expression<Func<Currency, string?>>[] SearchProperties =>
        [e => e.Code, e => e.OfficialName, e => e.Symbol, e => e.NumericCode];

    protected override Dictionary<string, Expression<Func<Currency, object?>>> SortFields =>
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["code"] = e => e.Code,
            ["officialName"] = e => e.OfficialName,
            ["symbol"] = e => e.Symbol,
            ["isActive"] = e => e.IsActive,
            ["isSalesEnabled"] = e => e.IsSalesEnabled,
            ["needsReview"] = e => e.NeedsReview,
            ["createdAt"] = e => e.CreatedAt,
        };

    protected override string DefaultSortField => "code";
    protected override SortDirection DefaultSortDirection => SortDirection.Asc;

    public Task<Currency?> GetByCodeAsync(string code, CancellationToken ct = default)
    {
        var normalized = Currency.NormalizeCode(code);
        return Context.Set<Currency>().FirstOrDefaultAsync(x => x.Code == normalized, ct);
    }

    public Task<bool> ExistsByCodeAsync(string code, CancellationToken ct = default)
    {
        var normalized = Currency.NormalizeCode(code);
        return Context.Set<Currency>().AnyAsync(x => x.Code == normalized && x.IsActive, ct);
    }

    public Task<List<Currency>> FindAllUnfilteredAsync(CancellationToken ct = default) =>
        Context.Set<Currency>().IgnoreQueryFilters().ToListAsync(ct);
}
