using Sales.Domain.Entities;
using Setup.Domain.Repositories;

namespace Sales.Domain.Repositories;

public interface IBookingRecommendationRepository : IEntityRepository<BookingRecommendation>
{
    Task<List<BookingRecommendation>> ListByBookingAsync(
        Guid bookingId,
        CancellationToken ct = default
    );

    Task<List<BookingRecommendation>> ListByItemAsync(
        Guid bookingItemId,
        CancellationToken ct = default
    );

    Task<int> MaxOrderAsync(Guid bookingId, CancellationToken ct = default);
}
