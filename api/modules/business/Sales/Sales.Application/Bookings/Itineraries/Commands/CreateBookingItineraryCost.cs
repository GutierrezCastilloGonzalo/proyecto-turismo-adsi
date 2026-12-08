using Catalog.Domain;
using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Sales.Application.Bookings.Itineraries.Dtos;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Itineraries.Commands;

public sealed record CreateBookingItineraryCostCommand(
    Guid BookingId,
    Guid DayId,
    Guid ServiceId,
    Guid? SupplierId,
    string BillingUnit,
    decimal Quantity,
    decimal? UnitPrice,
    Guid? CurrencyId
) : IRequest<BookingItineraryCostResponse>;

public sealed class CreateBookingItineraryCostValidator
    : AbstractValidator<CreateBookingItineraryCostCommand>
{
    public CreateBookingItineraryCostValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.DayId).NotEmpty();
        RuleFor(x => x.ServiceId).NotEmpty().WithMessage("El servicio es obligatorio.");
        RuleFor(x => x.BillingUnit).NotEmpty().WithMessage("La unidad comercial es obligatoria.");
    }
}

public sealed class CreateBookingItineraryCostHandler(
    IUnitOfWork uow,
    IValidator<CreateBookingItineraryCostCommand> validator,
    IBookingRepository bookings,
    IBookingItineraryRepository days,
    IBookingItineraryCostRepository dayCosts,
    IServiceRepository services,
    BookingItemCostSynchronizer synchronizer
) : CommandHandler<CreateBookingItineraryCostCommand, BookingItineraryCostResponse>(uow, validator)
{
    protected override async Task<BookingItineraryCostResponse> Execute(
        CreateBookingItineraryCostCommand request,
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

        var service = await services.FindByIdAsync(request.ServiceId, ct);
        if (service is null)
            throw new NotFoundException($"Servicio con Id '{request.ServiceId}' no encontrado.");
        if (!BillingRules.IsUnitAllowed(service.ServiceType, request.BillingUnit))
            throw new ConflictException(
                $"Un servicio {service.ServiceType} no se puede costear por {request.BillingUnit}."
            );

        var cost = new BookingItineraryCost(
            day.Id,
            request.ServiceId,
            request.SupplierId,
            request.BillingUnit,
            request.Quantity,
            request.UnitPrice,
            request.CurrencyId
        );
        dayCosts.Add(cost);
        day.MarkEdited();

        await synchronizer.AdjustForCreatedCostAsync(booking, day, cost, ct);

        // Nombres de servicio/proveedor/moneda los resuelve el GET de la lista.
        return cost.ToResponse(null);
    }
}
