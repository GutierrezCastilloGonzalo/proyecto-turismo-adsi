using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Itineraries;

/// <summary>Lo que todos los comandos del itinerario comprueban antes de tocar nada.</summary>
internal static class BookingItineraryAccess
{
    public static async Task<Booking> EditableBookingAsync(
        IBookingRepository bookings,
        Guid bookingId,
        CancellationToken ct
    )
    {
        var booking = await bookings.FindByIdAsync(bookingId, ct);
        if (booking is null)
            throw new NotFoundException($"Reserva con Id '{bookingId}' no encontrada.");
        if (!booking.CanEdit)
            throw new ConflictException(
                "El itinerario solo se puede cambiar mientras la reserva esté en estado Cotización."
            );
        return booking;
    }

    public static async Task<BookingItinerary> DayOfBookingAsync(
        IBookingItineraryRepository days,
        Guid bookingId,
        Guid dayId,
        CancellationToken ct
    )
    {
        var day = await days.FindByIdAsync(dayId, ct);
        if (day is null || day.BookingId != bookingId)
            throw new NotFoundException($"Día con Id '{dayId}' no encontrado en esta reserva.");
        return day;
    }
}
