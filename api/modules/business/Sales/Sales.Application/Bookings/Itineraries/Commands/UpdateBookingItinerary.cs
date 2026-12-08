using FluentValidation;
using MediatR;
using RichContent;
using Sales.Application.Bookings.Itineraries.Dtos;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;

namespace Sales.Application.Bookings.Itineraries.Commands;

public sealed record UpdateBookingItineraryCommand(
    Guid BookingId,
    Guid DayId,
    string Title,
    string? Description
) : IRequest<BookingItineraryResponse>;

public sealed class UpdateBookingItineraryValidator
    : AbstractValidator<UpdateBookingItineraryCommand>
{
    public UpdateBookingItineraryValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.DayId).NotEmpty();
        RuleFor(x => x.Title)
            .NotEmpty()
            .WithMessage("El título es obligatorio.")
            .MaximumLength(BookingItinerary.TitleMaxLength);
        RuleFor(x => x.Description).Custom(BookingItineraryText.ValidateDescription);
    }
}

public sealed class UpdateBookingItineraryHandler(
    IUnitOfWork uow,
    IValidator<UpdateBookingItineraryCommand> validator,
    IBookingRepository bookings,
    IBookingItineraryRepository days,
    IBookingItemRepository bookingItems
) : CommandHandler<UpdateBookingItineraryCommand, BookingItineraryResponse>(uow, validator)
{
    protected override async Task<BookingItineraryResponse> Execute(
        UpdateBookingItineraryCommand request,
        CancellationToken ct
    )
    {
        var booking = await BookingItineraryAccess.EditableBookingAsync(
            bookings,
            request.BookingId,
            ct
        );
        var day = await BookingItineraryAccess.DayOfBookingAsync(
            days,
            booking.Id,
            request.DayId,
            ct
        );

        day.Update(request.Title, RichContentSanitizer.Sanitize(request.Description).Html);

        var tourName = day.BookingItemId is { } itemId
            ? (await bookingItems.FindByIdAsync(itemId, ct))?.TourName
            : null;
        // Los costos no cambian acá; el cliente ya los tiene y refresca la lista completa.
        return day.ToResponse(tourName, []);
    }
}
