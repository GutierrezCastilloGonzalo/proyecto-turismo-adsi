using FluentValidation;
using MediatR;
using Sales.Application.Bookings.Dtos;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;

namespace Sales.Application.Bookings.Itineraries.Commands;

public sealed record DeleteBookingItineraryCommand(Guid BookingId, Guid DayId)
    : IRequest<MessageResponse>;

public sealed class DeleteBookingItineraryValidator
    : AbstractValidator<DeleteBookingItineraryCommand>
{
    public DeleteBookingItineraryValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.DayId).NotEmpty();
    }
}

public sealed class DeleteBookingItineraryHandler(
    IUnitOfWork uow,
    IValidator<DeleteBookingItineraryCommand> validator,
    IBookingRepository bookings,
    IBookingItineraryRepository days,
    IBookingItineraryCostRepository dayCosts,
    BookingItineraryCloner cloner,
    BookingItemCostSynchronizer synchronizer
) : CommandHandler<DeleteBookingItineraryCommand, MessageResponse>(uow, validator)
{
    protected override async Task<MessageResponse> Execute(
        DeleteBookingItineraryCommand request,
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

        var costs = await dayCosts.ListByItineraryIdsAsync([day.Id], ct);
        await synchronizer.AdjustForDeletedDayAsync(booking, day, costs, ct);

        var all = await days.ListByBookingAsync(booking.Id, ct);
        days.Remove(day);
        await cloner.RenumberAsync([.. all.Where(x => x.Id != day.Id)], ct);

        return new MessageResponse("Día eliminado correctamente.");
    }
}
