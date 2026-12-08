using FluentValidation;
using MediatR;
using RichContent;
using Sales.Application.Bookings.Itineraries.Dtos;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;

namespace Sales.Application.Bookings.Itineraries.Commands;

/// <summary>Día agregado a mano al final del paquete: sin línea de tour ni plantilla.</summary>
public sealed record CreateBookingItineraryCommand(
    Guid BookingId,
    string Title,
    string? Description
) : IRequest<BookingItineraryResponse>;

public sealed class CreateBookingItineraryValidator
    : AbstractValidator<CreateBookingItineraryCommand>
{
    public CreateBookingItineraryValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.Title)
            .NotEmpty()
            .WithMessage("El título es obligatorio.")
            .MaximumLength(BookingItinerary.TitleMaxLength);
        RuleFor(x => x.Description).Custom(BookingItineraryText.ValidateDescription);
    }
}

public sealed class CreateBookingItineraryHandler(
    IUnitOfWork uow,
    IValidator<CreateBookingItineraryCommand> validator,
    IBookingRepository bookings,
    IBookingItineraryRepository days
) : CommandHandler<CreateBookingItineraryCommand, BookingItineraryResponse>(uow, validator)
{
    protected override async Task<BookingItineraryResponse> Execute(
        CreateBookingItineraryCommand request,
        CancellationToken ct
    )
    {
        var booking = await BookingItineraryAccess.EditableBookingAsync(
            bookings,
            request.BookingId,
            ct
        );
        var next = await days.MaxDayAsync(booking.Id, ct) + 1;
        var day = new BookingItinerary(
            booking.Id,
            null,
            next,
            request.Title,
            RichContentSanitizer.Sanitize(request.Description).Html
        );
        day.MarkEdited();
        days.Add(day);
        return day.ToResponse(null, []);
    }
}

/// <summary>El relato es HTML: se sanea como el de la plantilla y se reusa su mensaje.</summary>
internal static class BookingItineraryText
{
    public static void ValidateDescription<T>(
        string? value,
        FluentValidation.ValidationContext<T> context
    )
    {
        try
        {
            RichContentSanitizer.Sanitize(value);
        }
        catch (RichContentValidationException ex)
        {
            context.AddFailure(ex.Message);
        }
    }
}
