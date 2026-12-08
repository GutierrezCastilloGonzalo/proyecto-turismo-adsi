using FluentValidation;
using MediatR;
using Sales.Application.Bookings.Dtos;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Itineraries.Commands;

public sealed record DeleteBookingItineraryCostCommand(Guid BookingId, Guid DayId, Guid CostId)
    : IRequest<MessageResponse>;

public sealed class DeleteBookingItineraryCostValidator
    : AbstractValidator<DeleteBookingItineraryCostCommand>
{
    public DeleteBookingItineraryCostValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.DayId).NotEmpty();
        RuleFor(x => x.CostId).NotEmpty();
    }
}

public sealed class DeleteBookingItineraryCostHandler(
    IUnitOfWork uow,
    IValidator<DeleteBookingItineraryCostCommand> validator,
    IBookingRepository bookings,
    IBookingItineraryRepository days,
    IBookingItineraryCostRepository dayCosts,
    BookingItemCostSynchronizer synchronizer
) : CommandHandler<DeleteBookingItineraryCostCommand, MessageResponse>(uow, validator)
{
    protected override async Task<MessageResponse> Execute(
        DeleteBookingItineraryCostCommand request,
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
        var cost = await dayCosts.FindByIdAsync(request.CostId, ct);
        if (cost is null || cost.BookingItineraryId != day.Id)
            throw new NotFoundException(
                $"Costo con Id '{request.CostId}' no encontrado en este día."
            );

        await synchronizer.AdjustForDeletedCostAsync(booking, day, cost, ct);

        dayCosts.Remove(cost);
        day.MarkEdited();

        return new MessageResponse("Costo eliminado correctamente.");
    }
}
