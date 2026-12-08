using FluentValidation;
using MediatR;
using Sales.Application.Bookings.Dtos;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Itineraries.Commands;

/// <summary>
/// Reordena los días del paquete. Se manda la lista completa para que no haya ambigüedad. De
/// paso se recalcula el orden de los tours (<c>BookingItem.SortOrder</c>) desde la posición
/// del primer día de cada línea, y con él el nombre automático.
/// </summary>
public sealed record ReorderBookingItinerariesCommand(
    Guid BookingId,
    IReadOnlyList<Guid> OrderedIds
) : IRequest<MessageResponse>;

public sealed class ReorderBookingItinerariesValidator
    : AbstractValidator<ReorderBookingItinerariesCommand>
{
    public ReorderBookingItinerariesValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.OrderedIds).NotEmpty().WithMessage("Falta el orden de los días.");
        RuleFor(x => x.OrderedIds)
            .Must(ids => ids.Distinct().Count() == ids.Count)
            .WithMessage("Hay días repetidos en el orden.");
    }
}

public sealed class ReorderBookingItinerariesHandler(
    IUnitOfWork uow,
    IValidator<ReorderBookingItinerariesCommand> validator,
    IBookingRepository bookings,
    IBookingItineraryRepository days,
    IBookingItemRepository bookingItems,
    BookingItineraryCloner cloner
) : CommandHandler<ReorderBookingItinerariesCommand, MessageResponse>(uow, validator)
{
    protected override async Task<MessageResponse> Execute(
        ReorderBookingItinerariesCommand request,
        CancellationToken ct
    )
    {
        var booking = await BookingItineraryAccess.EditableBookingAsync(
            bookings,
            request.BookingId,
            ct
        );
        var all = await days.ListByBookingAsync(booking.Id, ct);
        var byId = all.ToDictionary(x => x.Id);

        if (
            request.OrderedIds.Count != all.Count
            || request.OrderedIds.Any(id => !byId.ContainsKey(id))
        )
            throw new ConflictException(
                "El orden tiene que incluir todos los días de la reserva, sin días de otra."
            );

        var ordered = request.OrderedIds.Select(id => byId[id]).ToList();
        await cloner.RenumberAsync(ordered, ct);

        // El tour cuyo primer día va antes es el que va primero en el paquete.
        var items = await bookingItems.ListByBookingIdAsync(booking.Id, ct);
        var firstDayByItem = ordered
            .Where(d => d.BookingItemId is not null)
            .Select((d, i) => (ItemId: d.BookingItemId!.Value, Position: i))
            .GroupBy(x => x.ItemId)
            .ToDictionary(g => g.Key, g => g.Min(x => x.Position));
        var tourLines = items
            .Where(x => x.IsTourLine)
            .OrderBy(x => firstDayByItem.GetValueOrDefault(x.Id, int.MaxValue))
            .ThenBy(x => x.SortOrder)
            .ToList();
        for (var i = 0; i < tourLines.Count; i++)
        {
            tourLines[i].SetSortOrder(i);
            foreach (
                var extra in items.Where(x => !x.IsTourLine && x.TourId == tourLines[i].TourId)
            )
                extra.SetSortOrder(i);
        }
        BookingPackageRules.Refresh(booking, items);

        return new MessageResponse("Orden actualizado.");
    }
}
