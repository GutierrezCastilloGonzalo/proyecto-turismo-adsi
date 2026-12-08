using IdentityLookup.Domain.Entities;
using IdentityLookup.Domain.Repositories;
using IdentityLookup.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IdentityLookup.Infrastructure.Repositories;

public class LegalEstablishmentCacheRepository(DbContext context)
    : IdentityLookupRepository<LegalEstablishmentCache>(context),
        ILegalEstablishmentCacheRepository
{
    public Task<List<LegalEstablishmentCache>> ListByContributorIdAsync(
        Guid contributorId,
        CancellationToken ct = default
    ) => Query().Where(e => e.SunatContributorCacheId == contributorId).ToListAsync(ct);
}
