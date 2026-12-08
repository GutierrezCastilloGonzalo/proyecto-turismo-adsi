using FluentValidation;
using MediatR;
using Sales.Application.BookingItems.Dtos;
using Sales.Application.Bookings.Dtos;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.BookingItems.Commands;

/// <summary>Solo la cantidad es editable — el monto unitario queda congelado desde el alta.</summary>
public sealed record UpdateBookingItemCommand(Guid BookingId, Guid Id, int Quantity)
    : IRequest<BookingItemResponse>;

public sealed class UpdateBookingItemValidator : AbstractValidator<UpdateBookingItemCommand>
{
    public UpdateBookingItemValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}

public sealed class UpdateBookingItemHandler(
    IUnitOfWork uow,
    IValidator<UpdateBookingItemCommand> validator,
    IBookingItemRepository bookingItems,
    IBookingRepository bookings,
    Bookings.Pricing.BookingPriceExplainer explainer
) : CommandHandler<UpdateBookingItemCommand, BookingItemResponse>(uow, validator)
{
    protected override async Task<BookingItemResponse> Execute(
        UpdateBookingItemCommand request,
        CancellationToken ct
    )
    {
        var entity = await bookingItems.FindByIdAsync(request.Id, ct);
        if (entity is null || entity.BookingId != request.BookingId)
            throw new NotFoundException($"Línea con Id '{request.Id}' no encontrada.");

        var booking = await bookings.FindByIdAsync(entity.BookingId, ct);
        if (booking is null)
            throw new NotFoundException($"Reserva con Id '{entity.BookingId}' no encontrada.");
        if (!booking.CanEdit)
            throw new ConflictException(
                "Solo se pueden editar líneas mientras la reserva esté en estado Cotización."
            );

        var previousSubtotal = entity.Subtotal;
        entity.UpdateQuantity(request.Quantity);

        booking.RecalculateTotal(booking.TotalAmount - previousSubtotal + entity.Subtotal);

        var warnings = new List<BookingWarning>();
        if (entity.Quantity > booking.PaxCount)
            warnings.Add(
                new BookingWarning(
                    "PAX_EXCEEDED",
                    $"«{entity.TourName}» lleva {entity.Quantity} pax y la cabecera {booking.PaxCount}."
                )
            );

        return entity.ToResponse(
            priceBreakdown: await explainer.ExplainAsync(entity, booking.MainCurrency, ct),
            warnings: warnings
        );
    }
}
