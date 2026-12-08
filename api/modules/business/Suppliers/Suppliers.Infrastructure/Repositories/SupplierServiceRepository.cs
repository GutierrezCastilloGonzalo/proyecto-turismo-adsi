using Microsoft.EntityFrameworkCore;
using Setup.Infrastructure.Persistence;
using Suppliers.Domain.Entities;
using Suppliers.Domain.Repositories;

namespace Suppliers.Infrastructure.Repositories;

public sealed class SupplierServiceRepository(DbContext context)
    : Repository<SupplierService>(context),
        ISupplierServiceRepository
{
    public Task<SupplierService?> FindAsync(
        Guid supplierId,
        Guid serviceId,
        CancellationToken ct = default
    ) =>
        Query()
            .Include(x => x.Currency)
            .FirstOrDefaultAsync(x => x.SupplierId == supplierId && x.ServiceId == serviceId, ct);

    public async Task<IReadOnlyList<SupplierService>> ListBySupplierIdAsync(
        Guid supplierId,
        CancellationToken ct = default
    ) =>
        await Query()
            .Include(x => x.Currency)
            .Where(x => x.SupplierId == supplierId)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<SupplierService>> ListByServiceIdAsync(
        Guid serviceId,
        CancellationToken ct = default
    ) =>
        await Query()
            .Include(x => x.Currency)
            .Include(x => x.Supplier)
                .ThenInclude(s => s.Person)
            .Include(x => x.Supplier)
                .ThenInclude(s => s.Category)
            .Where(x => x.ServiceId == serviceId)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Guid>> ListDistinctServiceIdsAsync(
        CancellationToken ct = default
    ) => await Query().Select(x => x.ServiceId).Distinct().ToListAsync(ct);
}
