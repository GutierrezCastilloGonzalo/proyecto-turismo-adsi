using Microsoft.EntityFrameworkCore;
using Passengers.Domain.Entities;
using Passengers.Domain.Repositories;
using Setup.Infrastructure.Repositories;

namespace Passengers.Infrastructure.Repositories;

public sealed class PassengerRepository(DbContext context)
    : EntityRepository<Passenger>(context),
        IPassengerRepository
{
    /// <summary>
    /// Todos los pasajeros de la reserva, <b>archivados incluidos</b>.
    /// </summary>
    /// <remarks>
    /// Ignora el filtro global a propósito. Sin esto los archivados no llegan al admin, y archivar
    /// a alguien por error se vuelve irreversible desde la pantalla.
    /// </remarks>
    public async Task<IReadOnlyList<Passenger>> ListByBookingAsync(
        Guid bookingId,
        CancellationToken ct = default
    ) =>
        await Query()
            .IgnoreQueryFilters()
            .Where(x => x.BookingId == bookingId)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(ct);

    public async Task<int> CountActiveByBookingAsync(
        Guid bookingId,
        Guid? excludePassengerId = null,
        CancellationToken ct = default
    ) =>
        await Query()
            .Where(x =>
                x.BookingId == bookingId
                && x.IsActive
                && (excludePassengerId == null || x.Id != excludePassengerId)
            )
            .CountAsync(ct);

    public async Task<BookingPassengerInfo?> FindBookingInfoAsync(
        Guid bookingId,
        CancellationToken ct = default
    ) =>
        await Context
            .Set<Sales.Domain.Entities.Booking>()
            .Where(b => b.Id == bookingId && b.IsActive)
            .Select(b => new BookingPassengerInfo(b.Id, b.Status, b.PaxCount))
            .FirstOrDefaultAsync(ct);
}
