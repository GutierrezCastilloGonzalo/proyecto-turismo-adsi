using Sales.Domain.Entities;
using Setup.Domain.Repositories;

namespace Sales.Domain.Repositories;

public interface IBookingItemRepository : IEntityRepository<BookingItem>
{
    Task<IReadOnlyList<BookingItem>> ListByBookingIdAsync(
        Guid bookingId,
        CancellationToken ct = default
    );

    Task<int> CountByBookingIdAsync(Guid bookingId, CancellationToken ct = default);

    Task<decimal> SumSubtotalByBookingIdAsync(Guid bookingId, CancellationToken ct = default);
}
