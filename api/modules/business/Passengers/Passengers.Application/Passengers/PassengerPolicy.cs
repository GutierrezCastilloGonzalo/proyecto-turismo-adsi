using Passengers.Domain.Repositories;
using Sales.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Passengers.Application.Passengers;

/// <summary>
/// Reglas de negocio sobre pasajeros a nivel de reserva (estado no cancelado y cupo <= PaxCount).
/// </summary>
public static class PassengerPolicy
{
    public static async Task<BookingPassengerInfo> EnsureBookingAcceptsPassengersAsync(
        IPassengerRepository passengers,
        Guid bookingId,
        CancellationToken ct
    )
    {
        var booking =
            await passengers.FindBookingInfoAsync(bookingId, ct)
            ?? throw new NotFoundException($"Reserva con Id '{bookingId}' no encontrada.");

        if (booking.BookingStatus == Booking.StatusCancelled)
            throw new ConflictException(
                "La reserva está cancelada: no se pueden cargar ni editar sus pasajeros."
            );

        return booking;
    }

    public static async Task EnsureSeatAvailableAsync(
        IPassengerRepository passengers,
        BookingPassengerInfo booking,
        Guid? excludePassengerId,
        CancellationToken ct
    )
    {
        var loaded = await passengers.CountActiveByBookingAsync(
            booking.BookingId,
            excludePassengerId,
            ct
        );

        if (loaded >= booking.PaxCount)
        {
            throw new ConflictException(
                $"La reserva es para {booking.PaxCount} pasajero(s) y ya tiene {loaded} cargado(s). "
                    + "Actualiza el PAX de la reserva antes de cargar otro pasajero."
            );
        }
    }
}
