using Setup.Domain.Repositories;
using Suppliers.Domain.Entities;

namespace Suppliers.Domain.Repositories;

public interface ISupplierCategoryRepository : IEntityRepository<SupplierCategory>
{
    Task<bool> ExistsByNameAsync(string name, CancellationToken ct = default);
    Task<bool> ExistsByNameExcludingIdAsync(
        string name,
        Guid excludeId,
        CancellationToken ct = default
    );
}
