using Sales.Domain.Entities;
using Setup.Domain.Repositories;

namespace Sales.Domain.Repositories;

public interface ICustomerRepository : IEntityRepository<Customer>
{
    Task<Customer?> FindByPersonIdAsync(Guid personId, CancellationToken ct = default);
}
