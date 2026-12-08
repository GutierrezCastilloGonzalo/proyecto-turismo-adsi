using Catalog.Domain.Repositories;
using FluentValidation;
using MediatR;
using Pricing.Application.Shared.Services;
using Pricing.Application.Variants.Services;
using Sales.Application.BookingItems.Dtos;
using Sales.Application.Bookings;
using Sales.Application.Bookings.Itineraries;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.BookingItems.Commands;

/// <summary>Borrado físico — un ítem de una cotización en curso no necesita historial propio.</summary>
public sealed record DeleteBookingItemCommand(Guid BookingId, Guid Id) : IRequest<MessageResponse>;

public sealed class DeleteBookingItemValidator : AbstractValidator<DeleteBookingItemCommand>
{
    public DeleteBookingItemValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.Id).NotEmpty();
    }
}

public sealed class DeleteBookingItemHandler(
    IUnitOfWork uow,
    IValidator<DeleteBookingItemCommand> validator,
    IBookingItemRepository bookingItems,
    IBookingRepository bookings,
    IVariantPricingService pricing,
    ICurrencyRepository currencies,
    ICurrencyConversionService currencyConversion,
    BookingItineraryCloner itineraryCloner,
    Bookings.Services.BookingServiceCloner serviceCloner,
    Bookings.Recommendations.BookingRecommendationCloner recommendationCloner
) : CommandHandler<DeleteBookingItemCommand, MessageResponse>(uow, validator)
{
    protected override async Task<MessageResponse> Execute(
        DeleteBookingItemCommand request,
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
                "Solo se pueden quitar líneas mientras la reserva esté en estado Cotización."
            );

        var siblings = await bookingItems.ListByBookingIdAsync(booking.Id, ct);

        // La última variante de un tour se lleva consigo sus extras; para no dejar extras
        // huérfanos se pide quitarlos antes.
        if (
            entity.IsTourLine
            && !siblings.Any(x => x.IsTourLine && x.TourId == entity.TourId && x.Id != entity.Id)
            && siblings.Any(x => !x.IsTourLine && x.TourId == entity.TourId)
        )
            throw new ConflictException("Quita primero los extras de este tour.");

        // Si queda otra línea hermana del mismo tour, reasignamos el snapshot compartido y
        // ajustamos los costos PER_PERSON al nuevo total de pax; si era la última, limpiamos todo.
        if (entity.IsTourLine)
        {
            var survivingTourItems = siblings
                .Where(x => x.IsTourLine && x.TourId == entity.TourId && x.Id != entity.Id)
                .ToList();
            var survivingSibling = survivingTourItems.FirstOrDefault();

            if (survivingSibling is not null)
            {
                var remainingTourPax = survivingTourItems.Sum(x => x.Quantity);
                await itineraryCloner.ReassignItemAsync(
                    booking.Id,
                    entity.Id,
                    survivingSibling.Id,
                    ct
                );
                await serviceCloner.ReassignItemAsync(entity.Id, survivingSibling.Id, ct);
                await recommendationCloner.ReassignItemAsync(entity.Id, survivingSibling.Id, ct);
                await itineraryCloner.SyncPerPersonQuantitiesAsync(
                    booking.Id,
                    [.. survivingTourItems.Select(x => x.Id)],
                    remainingTourPax,
                    ct
                );
                await BookingTourPricingSync.SyncSiblingPricesAsync(
                    booking,
                    survivingTourItems,
                    remainingTourPax,
                    uow,
                    pricing,
                    currencies,
                    currencyConversion,
                    ct
                );
            }
            else
            {
                await itineraryCloner.RemoveForItemAsync(booking.Id, entity.Id, ct);
                await serviceCloner.RemoveForItemAsync(booking.Id, entity.Id, ct);
                await recommendationCloner.RemoveForItemAsync(booking.Id, entity.Id, ct);
            }
        }

        bookingItems.Remove(entity);
        BookingPackageRules.Refresh(booking, [.. siblings.Where(x => x.Id != entity.Id)]);

        return new MessageResponse("Línea eliminada correctamente.");
    }
}
