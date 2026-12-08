using Microsoft.EntityFrameworkCore;
using Purchases.Domain.Entities;
using Purchases.Domain.Repositories;
using Setup.Infrastructure.Repositories;

namespace Purchases.Infrastructure.Repositories;

public sealed class SupplierPaymentRepository(DbContext context)
    : EntityRepository<SupplierPayment>(context),
        ISupplierPaymentRepository
{
    public async Task<IReadOnlyList<SupplierPayment>> ListByOrderAsync(
        Guid purchaseOrderId,
        CancellationToken ct = default
    ) =>
        await Query()
            .Where(x => x.PurchaseOrderId == purchaseOrderId)
            .OrderByDescending(x => x.PaymentDate)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<SupplierPayment>> ListByOrdersAsync(
        IReadOnlyCollection<Guid> purchaseOrderIds,
        CancellationToken ct = default
    )
    {
        if (purchaseOrderIds.Count == 0)
            return [];

        return await Query()
            .Where(x => purchaseOrderIds.Contains(x.PurchaseOrderId))
            .OrderByDescending(x => x.PaymentDate)
            .ToListAsync(ct);
    }

    public Task<Guid?> FindOrderIdAsync(Guid paymentId, CancellationToken ct = default) =>
        Query()
            .Where(x => x.Id == paymentId)
            .Select(x => (Guid?)x.PurchaseOrderId)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, decimal>> SumActiveByOrdersAsync(
        IReadOnlyCollection<Guid> purchaseOrderIds,
        CancellationToken ct = default
    )
    {
        if (purchaseOrderIds.Count == 0)
            return new Dictionary<Guid, decimal>();

        var rows = await Query()
            .Where(x => x.IsActive && purchaseOrderIds.Contains(x.PurchaseOrderId))
            .GroupBy(x => x.PurchaseOrderId)
            .Select(g => new { OrderId = g.Key, Total = g.Sum(x => x.Amount) })
            .ToListAsync(ct);

        return rows.ToDictionary(x => x.OrderId, x => x.Total);
    }
}
