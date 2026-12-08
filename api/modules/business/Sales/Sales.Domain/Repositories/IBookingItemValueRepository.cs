using Sales.Domain.Entities;
using Setup.Domain.Repositories;

namespace Sales.Domain.Repositories;

public interface IBookingItemValueRepository : IEntityRepository<BookingItemValue>
{
    Task<IReadOnlyList<BookingItemValue>> ListByItemAsync(
        Guid bookingItemId,
        CancellationToken ct = default
    );

    /// <summary>De varias líneas a la vez, para no hacer N+1 al listar una reserva.</summary>
    Task<IReadOnlyList<BookingItemValue>> ListByItemsAsync(
        IReadOnlyCollection<Guid> bookingItemIds,
        CancellationToken ct = default
    );
}
