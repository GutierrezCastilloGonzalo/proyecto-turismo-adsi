using Sales.Domain.Entities;
using Setup.Domain.Repositories;

namespace Sales.Domain.Repositories;

public interface IReversalReasonRepository : IEntityRepository<ReversalReason>
{
    Task<ReversalReason?> FindByNameAsync(string name, CancellationToken ct = default);
}
