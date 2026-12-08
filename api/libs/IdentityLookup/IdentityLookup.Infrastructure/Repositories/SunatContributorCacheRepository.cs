using IdentityLookup.Domain.Entities;
using IdentityLookup.Domain.Repositories;
using IdentityLookup.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IdentityLookup.Infrastructure.Repositories;

public class SunatContributorCacheRepository(DbContext context)
    : IdentityLookupEntityRepository<SunatContributorCache>(context),
        ISunatContributorCacheRepository
{
    protected override IQueryable<SunatContributorCache> ApplyIncludes(
        IQueryable<SunatContributorCache> query
    ) => query.Include(e => e.LegalRepresentatives);

    protected override IQueryable<SunatContributorCache> ApplyTextSearch(
        IQueryable<SunatContributorCache> query,
        string? search
    )
    {
        if (string.IsNullOrWhiteSpace(search))
            return query;
        var term = search.Trim().ToLower();
        return query.Where(e =>
            e.Ruc.ToLower().Contains(term)
            || (e.BusinessName != null && e.BusinessName.ToLower().Contains(term))
        );
    }

    public Task<SunatContributorCache?> FindByRucAsync(
        string ruc,
        CancellationToken ct = default
    ) => ApplyIncludes(Query()).FirstOrDefaultAsync(e => e.Ruc == ruc, ct);
}
