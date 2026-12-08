using Microsoft.EntityFrameworkCore;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Infrastructure.Repositories;

namespace Sales.Infrastructure.Repositories;

public sealed class BookingItemRepository(DbContext context)
    : EntityRepository<BookingItem>(context),
        IBookingItemRepository
{
    public async Task<IReadOnlyList<BookingItem>> ListByBookingIdAsync(
        Guid bookingId,
        CancellationToken ct = default
    ) =>
        await ApplyIncludes(Query())
            .Where(x => x.BookingId == bookingId)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(ct);

    public Task<int> CountByBookingIdAsync(Guid bookingId, CancellationToken ct = default) =>
        Query().CountAsync(x => x.BookingId == bookingId, ct);

    public Task<decimal> SumSubtotalByBookingIdAsync(
        Guid bookingId,
        CancellationToken ct = default
    ) => Query().Where(x => x.BookingId == bookingId).SumAsync(x => x.Subtotal, ct);
}
