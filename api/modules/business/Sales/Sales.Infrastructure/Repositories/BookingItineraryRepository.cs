using Microsoft.EntityFrameworkCore;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Infrastructure.Repositories;

namespace Sales.Infrastructure.Repositories;

public sealed class BookingItineraryRepository(DbContext context)
    : EntityRepository<BookingItinerary>(context),
        IBookingItineraryRepository
{
    public Task<List<BookingItinerary>> ListByBookingAsync(
        Guid bookingId,
        CancellationToken ct = default
    ) => Query().Where(x => x.BookingId == bookingId).OrderBy(x => x.DayNumber).ToListAsync(ct);

    public Task<List<BookingItinerary>> ListByItemAsync(
        Guid bookingItemId,
        CancellationToken ct = default
    ) =>
        Query()
            .Where(x => x.BookingItemId == bookingItemId)
            .OrderBy(x => x.DayNumber)
            .ToListAsync(ct);

    public async Task<int> MaxDayAsync(Guid bookingId, CancellationToken ct = default) =>
        await Query()
            .Where(x => x.BookingId == bookingId)
            .Select(x => (int?)x.DayNumber)
            .MaxAsync(ct)
        ?? 0;
}
