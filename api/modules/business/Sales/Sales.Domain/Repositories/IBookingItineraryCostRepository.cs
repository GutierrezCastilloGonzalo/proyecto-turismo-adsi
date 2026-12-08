using Sales.Domain.Entities;
using Setup.Domain.Repositories;

namespace Sales.Domain.Repositories;

public interface IBookingItineraryCostRepository : IEntityRepository<BookingItineraryCost>
{
    Task<List<BookingItineraryCost>> ListByItineraryIdsAsync(
        IReadOnlyCollection<Guid> bookingItineraryIds,
        CancellationToken ct = default
    );
}
