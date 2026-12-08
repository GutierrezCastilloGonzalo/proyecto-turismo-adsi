using Sales.Domain.Entities;
using Setup.Domain.Repositories;

namespace Sales.Domain.Repositories;

public interface IBookingServiceRepository : IEntityRepository<BookingService>
{
    Task<List<BookingService>> ListByBookingAsync(Guid bookingId, CancellationToken ct = default);

    Task<List<BookingService>> ListByItemAsync(Guid bookingItemId, CancellationToken ct = default);

    Task<int> MaxOrderAsync(Guid bookingId, CancellationToken ct = default);
}
