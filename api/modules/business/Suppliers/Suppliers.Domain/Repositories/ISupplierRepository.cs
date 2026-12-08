using Setup.Domain.Repositories;
using Suppliers.Domain.Entities;

namespace Suppliers.Domain.Repositories;

public interface ISupplierRepository : IEntityRepository<Supplier>
{
    Task<Supplier?> FindByPersonIdAsync(Guid personId, CancellationToken ct = default);
}
