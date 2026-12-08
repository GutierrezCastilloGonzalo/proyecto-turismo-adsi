using IdentityLookup.Domain.Entities;

namespace IdentityLookup.Domain.Repositories;

public interface INaturalPersonCacheRepository : IIdentityLookupEntityRepository<NaturalPersonCache>
{
    Task<NaturalPersonCache?> FindByDniAsync(string dni, CancellationToken ct = default);

    Task<NaturalPersonCache?> FindByDniIncludingLocalAsync(
        string dni,
        CancellationToken ct = default
    );
}
