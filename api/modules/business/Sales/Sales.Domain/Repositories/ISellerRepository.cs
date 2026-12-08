using Sales.Domain.Entities;
using Setup.Domain.Repositories;

namespace Sales.Domain.Repositories;

public interface ISellerRepository : IEntityRepository<Seller>
{
    Task<Seller?> FindByPersonIdAsync(Guid personId, CancellationToken ct = default);

    Task<Seller?> FindByAccountIdAsync(Guid accountId, CancellationToken ct = default);
}
