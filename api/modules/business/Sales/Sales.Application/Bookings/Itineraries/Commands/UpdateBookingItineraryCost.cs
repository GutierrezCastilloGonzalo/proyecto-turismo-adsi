using Catalog.Domain;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Sales.Application.Bookings.Itineraries.Dtos;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Itineraries.Commands;

public sealed record UpdateBookingItineraryCostCommand(
    Guid BookingId,
    Guid DayId,
    Guid CostId,
    Guid ServiceId,
    Guid? SupplierId,
    string BillingUnit,
    decimal Quantity,
    decimal? UnitPrice,
    Guid? CurrencyId
) : IRequest<BookingItineraryCostResponse>;

public sealed class UpdateBookingItineraryCostValidator
    : AbstractValidator<UpdateBookingItineraryCostCommand>
{
    public UpdateBookingItineraryCostValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.DayId).NotEmpty();
        RuleFor(x => x.CostId).NotEmpty();
        RuleFor(x => x.ServiceId).NotEmpty().WithMessage("El servicio es obligatorio.");
        RuleFor(x => x.BillingUnit).NotEmpty().WithMessage("La unidad comercial es obligatoria.");
    }
}

public sealed class UpdateBookingItineraryCostHandler(
    IUnitOfWork uow,
    IValidator<UpdateBookingItineraryCostCommand> validator,
    IBookingRepository bookings,
    IBookingItineraryRepository days,
    IBookingItineraryCostRepository dayCosts,
    IServiceRepository services,
    IBookingItemRepository bookingItems,
    BookingItemCostSynchronizer synchronizer
) : CommandHandler<UpdateBookingItineraryCostCommand, BookingItineraryCostResponse>(uow, validator)
{
    protected override async Task<BookingItineraryCostResponse> Execute(
        UpdateBookingItineraryCostCommand request,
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

        var service = await services.FindByIdAsync(request.ServiceId, ct);
        if (service is null)
            throw new NotFoundException($"Servicio con Id '{request.ServiceId}' no encontrado.");
        if (!BillingRules.IsUnitAllowed(service.ServiceType, request.BillingUnit))
            throw new ConflictException(
                $"Un servicio {service.ServiceType} no se puede costear por {request.BillingUnit}."
            );

        decimal oldShare = 0m;
        if (day.BookingItemId.HasValue)
        {
            var item = await bookingItems.FindByIdAsync(day.BookingItemId.Value, ct);
            if (item is not null)
            {
                oldShare = await synchronizer.CostShareInMainCurrencyAsync(
                    cost,
                    item,
                    booking.MainCurrency,
                    ct
                );
            }
        }

        cost.Update(
            request.ServiceId,
            request.SupplierId,
            request.BillingUnit,
            request.Quantity,
            request.UnitPrice,
            request.CurrencyId
        );
        day.MarkEdited();

        await synchronizer.AdjustForUpdatedCostAsync(booking, day, oldShare, cost, ct);

        return cost.ToResponse(null);
    }
}
