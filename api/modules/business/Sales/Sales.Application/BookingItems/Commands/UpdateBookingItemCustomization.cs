using FluentValidation;
using MediatR;
using Sales.Application.BookingItems.Dtos;
using Sales.Application.Bookings.Pricing;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.BookingItems.Commands;

/// <summary>
/// Notas de personalización de la línea (`note`) o desmarcado manual (`clear`). El flag se
/// enciende solo al editar el snapshot; apagarlo es siempre una acción manual explícita.
/// </summary>
public sealed record UpdateBookingItemCustomizationCommand(
    Guid BookingId,
    Guid Id,
    string? Note,
    bool Clear
) : IRequest<BookingItemResponse>;

public sealed class UpdateBookingItemCustomizationValidator
    : AbstractValidator<UpdateBookingItemCustomizationCommand>
{
    public UpdateBookingItemCustomizationValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Note).MaximumLength(500).When(x => x.Note is not null);
    }
}

public sealed class UpdateBookingItemCustomizationHandler(
    IUnitOfWork uow,
    IValidator<UpdateBookingItemCustomizationCommand> validator,
    IBookingItemRepository bookingItems,
    IBookingRepository bookings,
    BookingPriceExplainer explainer
) : CommandHandler<UpdateBookingItemCustomizationCommand, BookingItemResponse>(uow, validator)
{
    protected override async Task<BookingItemResponse> Execute(
        UpdateBookingItemCustomizationCommand request,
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

        if (request.Clear)
            entity.UnmarkCustomized();
        else if (!string.IsNullOrWhiteSpace(request.Note))
            entity.MarkCustomized(request.Note);
        else
            throw new DomainException("Indica una nota o marca desmarcar.");

        var breakdown = await explainer.ExplainAsync(entity, booking.MainCurrency, ct);
        return entity.ToResponse(priceBreakdown: breakdown);
    }
}
