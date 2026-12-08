using Passengers.Domain.Entities;
using Setup.Domain.Repositories;

namespace Passengers.Domain.Repositories;

public interface IPassengerRepository : IEntityRepository<Passenger>
{
    /// <summary>Todos los pasajeros de una reserva. Incluye archivados.</summary>
    Task<IReadOnlyList<Passenger>> ListByBookingAsync(
        Guid bookingId,
        CancellationToken ct = default
    );

    /// <summary>
    /// Cuántos pasajeros activos tiene la reserva. <paramref name="excludePassengerId"/> deja fuera
    /// al pasajero que se está reactivando para no contarlo dos veces.
    /// </summary>
    Task<int> CountActiveByBookingAsync(
        Guid bookingId,
        Guid? excludePassengerId = null,
        CancellationToken ct = default
    );

    /// <summary>Estado y cupo total (PaxCount) de la reserva para validar antes de tocar pasajeros.</summary>
    Task<BookingPassengerInfo?> FindBookingInfoAsync(
        Guid bookingId,
        CancellationToken ct = default
    );
}

/// <summary>Lo mínimo de una reserva para validar antes de tocar un pasajero.</summary>
public sealed record BookingPassengerInfo(Guid BookingId, string BookingStatus, int PaxCount);
