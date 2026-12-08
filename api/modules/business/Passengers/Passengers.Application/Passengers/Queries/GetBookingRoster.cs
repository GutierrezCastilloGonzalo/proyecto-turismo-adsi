using FluentValidation;
using MediatR;
using Passengers.Application.Dtos;
using Passengers.Domain.Repositories;
using Sales.Domain.Repositories;
using Setup.Domain.Exceptions;

namespace Passengers.Application.Passengers.Queries;

/// <summary>
/// Todo lo que la pestaña de pasajeros necesita en una sola llamada: el cupo total de la reserva
/// (<c>PaxCount</c>) y la lista de pasajeros cargados y archivados.
/// </summary>
public sealed record GetBookingRosterQuery(Guid BookingId) : IRequest<BookingRosterResponse>;

public sealed class GetBookingRosterQueryValidator : AbstractValidator<GetBookingRosterQuery>
{
    public GetBookingRosterQueryValidator() => RuleFor(x => x.BookingId).NotEmpty();
}

public sealed class GetBookingRosterQueryHandler(
    IBookingRepository bookings,
    IPassengerRepository passengers,
    IValidator<GetBookingRosterQuery> validator
) : IRequestHandler<GetBookingRosterQuery, BookingRosterResponse>
{
    public async Task<BookingRosterResponse> Handle(
        GetBookingRosterQuery request,
        CancellationToken ct
    )
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var booking =
            await bookings.FindByIdAsync(request.BookingId, ct)
            ?? throw new NotFoundException($"Reserva con Id '{request.BookingId}' no encontrada.");

        var all = await passengers.ListByBookingAsync(booking.Id, ct);

        var active = all.Where(x => x.IsActive).OrderBy(x => x.CreatedAt).ToList();
        var archived = all.Where(x => !x.IsActive).OrderBy(x => x.CreatedAt).ToList();

        return new BookingRosterResponse(
            booking.Id,
            booking.Code,
            booking.Status,
            CanEdit: booking.Status != Sales.Domain.Entities.Booking.StatusCancelled,
            TotalSeats: booking.PaxCount,
            LoadedCount: active.Count,
            CompleteCount: active.Count(p => p.IsComplete),
            MissingCount: Math.Max(booking.PaxCount - active.Count, 0),
            Passengers: active.Select(x => x.ToResponse()).ToList(),
            ArchivedPassengers: archived.Select(x => x.ToResponse()).ToList()
        );
    }
}
