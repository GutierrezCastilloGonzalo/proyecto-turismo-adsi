using Microsoft.EntityFrameworkCore;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Infrastructure.Repositories;

namespace Sales.Infrastructure.Repositories;

public sealed class BookingItineraryCostRepository(DbContext context)
    : EntityRepository<BookingItineraryCost>(context),
        IBookingItineraryCostRepository
{
    protected override IQueryable<BookingItineraryCost> ApplyIncludes(
        IQueryable<BookingItineraryCost> query
    ) => query.Include(x => x.Supplier!).ThenInclude(s => s.Person).Include(x => x.Currency);

    public Task<List<BookingItineraryCost>> ListByItineraryIdsAsync(
        IReadOnlyCollection<Guid> bookingItineraryIds,
        CancellationToken ct = default
    ) =>
        bookingItineraryIds.Count == 0
            ? Task.FromResult(new List<BookingItineraryCost>())
            : ApplyIncludes(Query())
                .Where(x => bookingItineraryIds.Contains(x.BookingItineraryId))
                .OrderBy(x => x.CreatedAt)
                .ToListAsync(ct);
}
