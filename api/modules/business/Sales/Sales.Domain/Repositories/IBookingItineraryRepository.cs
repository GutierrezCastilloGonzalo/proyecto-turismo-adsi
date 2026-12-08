using Sales.Domain.Entities;
using Setup.Domain.Repositories;

namespace Sales.Domain.Repositories;

public interface IBookingItineraryRepository : IEntityRepository<BookingItinerary>
{
    /// <summary>Todos los días de la reserva, por número de día.</summary>
    Task<List<BookingItinerary>> ListByBookingAsync(Guid bookingId, CancellationToken ct = default);

    /// <summary>Los días que trajo una línea de tour.</summary>
    Task<List<BookingItinerary>> ListByItemAsync(
        Guid bookingItemId,
        CancellationToken ct = default
    );

    /// <summary>Último día usado; 0 si la reserva no tiene días.</summary>
    Task<int> MaxDayAsync(Guid bookingId, CancellationToken ct = default);
}
