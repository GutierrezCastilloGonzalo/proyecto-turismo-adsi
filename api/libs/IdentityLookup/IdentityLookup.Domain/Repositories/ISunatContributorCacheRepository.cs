using IdentityLookup.Domain.Entities;

namespace IdentityLookup.Domain.Repositories;

public interface ISunatContributorCacheRepository
    : IIdentityLookupEntityRepository<SunatContributorCache>
{
    Task<SunatContributorCache?> FindByRucAsync(string ruc, CancellationToken ct = default);
}
