using Billing.Domain.Entities;
using Billing.Domain.Enums;
using Billing.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Setup.Infrastructure.Repositories;

namespace Billing.Infrastructure.Repositories;

public sealed class PaymentRepository(DbContext context)
    : EntityRepository<Payment>(context),
        IPaymentRepository
{
    public async Task<IReadOnlyList<Payment>> ListByHolderAsync(
        Guid paymentHolderId,
        CancellationToken ct = default
    ) =>
        await Query()
            .Where(x => x.PaymentHolderId == paymentHolderId)
            .OrderByDescending(x => x.PaymentDate)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Payment>> ListByBookingAsync(
        Guid bookingId,
        CancellationToken ct = default
    ) =>
        await Query()
            .Where(x => x.PaymentHolder.BookingId == bookingId)
            .OrderByDescending(x => x.PaymentDate)
            .ToListAsync(ct);

    public async Task<(IReadOnlyList<Payment> Items, int Total)> SearchAsync(
        string? status,
        string? search,
        DateTimeOffset? dateFrom,
        DateTimeOffset? dateTo,
        int page,
        int pageSize,
        CancellationToken ct = default
    )
    {
        var query = Query()
            .Include(x => x.PaymentHolder)
                .ThenInclude(x => x.Booking)
            .Where(x => x.IsActive);

        if (!string.IsNullOrWhiteSpace(status))
        {
            var parsed = Enum.Parse<PaymentStatus>(status, ignoreCase: true);
            query = query.Where(x => x.Status == parsed);
        }

        if (dateFrom is not null)
            query = query.Where(x => x.PaymentDate >= dateFrom);

        if (dateTo is not null)
            query = query.Where(x => x.PaymentDate <= dateTo);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.PaymentHolder.Booking.Code.ToLower().Contains(term)
                || x.PaymentHolder.FullName.ToLower().Contains(term)
                || (x.Reference != null && x.Reference.ToLower().Contains(term))
            );
        }

        var total = await query.CountAsync(ct);

        // Los más viejos primero: en una bandeja de verificación lo que lleva más tiempo esperando
        // es lo que más urge resolver.
        var items = await query
            .OrderBy(x => x.PaymentDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public async Task<decimal> SumApprovedAmountAsync(
        Guid paymentHolderId,
        CancellationToken ct = default
    )
    {
        var sums = await SumApprovedAmountByHoldersAsync([paymentHolderId], ct);
        return sums.TryGetValue(paymentHolderId, out var total) ? total : 0m;
    }

    /// <summary>
    /// Neto cobrado: los abonos suman y las devoluciones restan. Se resuelve en SQL con un CASE
    /// sobre <c>ReversesPaymentId</c> para no traer las filas y sumarlas en memoria.
    /// </summary>
    public async Task<IReadOnlyDictionary<Guid, decimal>> SumApprovedAmountByHoldersAsync(
        IReadOnlyCollection<Guid> paymentHolderIds,
        CancellationToken ct = default
    )
    {
        if (paymentHolderIds.Count == 0)
            return new Dictionary<Guid, decimal>();

        var rows = await Query()
            .Where(x =>
                x.IsActive
                && x.Status == PaymentStatus.Approved
                && paymentHolderIds.Contains(x.PaymentHolderId)
            )
            .GroupBy(x => x.PaymentHolderId)
            .Select(g => new
            {
                HolderId = g.Key,
                Total = g.Sum(x =>
                    x.ReversesPaymentId == null ? x.ConvertedAmount : -x.ConvertedAmount
                ),
            })
            .ToListAsync(ct);

        return rows.ToDictionary(x => x.HolderId, x => x.Total);
    }
}
