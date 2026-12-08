using IdentityLookup.Domain.Entities;
using IdentityLookup.Domain.Repositories;
using IdentityLookup.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IdentityLookup.Infrastructure.Repositories;

public class NaturalPersonCacheRepository(DbContext context)
    : IdentityLookupEntityRepository<NaturalPersonCache>(context),
        INaturalPersonCacheRepository
{
    protected override IQueryable<NaturalPersonCache> ApplyTextSearch(
        IQueryable<NaturalPersonCache> query,
        string? search
    )
    {
        if (string.IsNullOrWhiteSpace(search))
            return query;
        var term = search.Trim().ToLower();
        return query.Where(p => p.Dni.ToLower().Contains(term) || p.Name.ToLower().Contains(term));
    }

    public Task<NaturalPersonCache?> FindByDniAsync(string dni, CancellationToken ct = default) =>
        Query().FirstOrDefaultAsync(p => p.Dni == dni, ct);

    public Task<NaturalPersonCache?> FindByDniIncludingLocalAsync(
        string dni,
        CancellationToken ct = default
    )
    {
        var local = Context
            .Set<NaturalPersonCache>()
            .Local.FirstOrDefault(p => p.Dni == dni && p.IsActive);
        if (local is not null)
            return Task.FromResult<NaturalPersonCache?>(local);

        return FindByDniAsync(dni, ct);
    }
}
