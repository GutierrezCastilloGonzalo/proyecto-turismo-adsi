using Catalog.Domain.Entities;
using Setup.Domain.Repositories;

namespace Catalog.Domain.Repositories;

public interface ICurrencyCatalogSyncRunRepository : IEntityRepository<CurrencyCatalogSyncRun>
{
    Task<CurrencyCatalogSyncRun?> GetLatestAsync(CancellationToken ct = default);
}
