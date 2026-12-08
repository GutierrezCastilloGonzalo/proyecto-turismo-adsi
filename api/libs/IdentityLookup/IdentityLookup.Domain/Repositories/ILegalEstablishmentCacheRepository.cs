using IdentityLookup.Domain.Entities;

namespace IdentityLookup.Domain.Repositories;

public interface ILegalEstablishmentCacheRepository
    : IIdentityLookupRepository<LegalEstablishmentCache>
{
    Task<List<LegalEstablishmentCache>> ListByContributorIdAsync(
        Guid contributorId,
        CancellationToken ct = default
    );
}
