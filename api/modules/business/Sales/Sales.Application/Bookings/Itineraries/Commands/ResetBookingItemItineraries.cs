using FluentValidation;
using MediatR;
using Sales.Application.Bookings.Dtos;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Itineraries.Commands;

/// <summary>
/// Vuelve a la plantilla: borra los días que trajo la línea y los copia de nuevo. Los días
/// recopiados van al final del paquete.
/// </summary>
public sealed record ResetBookingItemItinerariesCommand(Guid BookingId, Guid BookingItemId)
    : IRequest<MessageResponse>;

public sealed class ResetBookingItemItinerariesValidator
    : AbstractValidator<ResetBookingItemItinerariesCommand>
{
    public ResetBookingItemItinerariesValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.BookingItemId).NotEmpty();
    }
}

public sealed class ResetBookingItemItinerariesHandler(
    IUnitOfWork uow,
    IValidator<ResetBookingItemItinerariesCommand> validator,
    IBookingRepository bookings,
    IBookingItemRepository bookingItems,
    BookingItineraryCloner cloner
) : CommandHandler<ResetBookingItemItinerariesCommand, MessageResponse>(uow, validator)
{
    protected override async Task<MessageResponse> Execute(
        ResetBookingItemItinerariesCommand request,
        CancellationToken ct
    )
    {
        var booking = await BookingItineraryAccess.EditableBookingAsync(
            bookings,
            request.BookingId,
            ct
        );
        var item = await bookingItems.FindByIdAsync(request.BookingItemId, ct);
        if (item is null || item.BookingId != booking.Id || !item.IsTourLine)
            throw new NotFoundException(
                $"Línea de tour con Id '{request.BookingItemId}' no encontrada en esta reserva."
            );

        var prevSubtotal = item.Subtotal;
        item.ResetToOriginalTariff();
        booking.RecalculateTotal(booking.TotalAmount - prevSubtotal + item.Subtotal);

        await cloner.RemoveForItemAsync(booking.Id, item.Id, ct);
        // Los días borrados siguen en el contexto hasta el SaveChanges final; MaxDay los vería.
        await Uow.SaveChangesAsync(ct);
        await cloner.CloneForItemAsync(booking, item, ct);

        return new MessageResponse("Itinerario restablecido desde la plantilla del tour.");
    }
}
