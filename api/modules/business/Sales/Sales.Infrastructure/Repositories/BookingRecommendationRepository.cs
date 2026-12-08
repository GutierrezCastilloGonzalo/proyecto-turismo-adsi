using Microsoft.EntityFrameworkCore;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Infrastructure.Repositories;

namespace Sales.Infrastructure.Repositories;

public sealed class BookingRecommendationRepository(DbContext context)
    : EntityRepository<BookingRecommendation>(context),
        IBookingRecommendationRepository
{
    public Task<List<BookingRecommendation>> ListByBookingAsync(
        Guid bookingId,
        CancellationToken ct = default
    ) => Query().Where(x => x.BookingId == bookingId).OrderBy(x => x.SortOrder).ToListAsync(ct);

    public Task<List<BookingRecommendation>> ListByItemAsync(
        Guid bookingItemId,
        CancellationToken ct = default
    ) =>
        Query()
            .Where(x => x.BookingItemId == bookingItemId)
            .OrderBy(x => x.SortOrder)
            .ToListAsync(ct);

    public async Task<int> MaxOrderAsync(Guid bookingId, CancellationToken ct = default) =>
        await Query()
            .Where(x => x.BookingId == bookingId)
            .Select(x => (int?)x.SortOrder)
            .MaxAsync(ct)
        ?? 0;
}
