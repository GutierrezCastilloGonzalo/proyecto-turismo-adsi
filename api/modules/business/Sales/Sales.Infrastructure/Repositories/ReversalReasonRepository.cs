using Microsoft.EntityFrameworkCore;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Infrastructure.Repositories;

namespace Sales.Infrastructure.Repositories;

public sealed class ReversalReasonRepository(DbContext context)
    : EntityRepository<ReversalReason>(context),
        IReversalReasonRepository
{
    public Task<ReversalReason?> FindByNameAsync(string name, CancellationToken ct = default)
    {
        var normalized = name.Trim().ToLower();
        return Query().FirstOrDefaultAsync(x => x.Name.ToLower() == normalized, ct);
    }
}
