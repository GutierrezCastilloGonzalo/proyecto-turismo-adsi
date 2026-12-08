using Catalog.Domain.Entities;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Pricing.Application.Shared.Services;
using Sales.Application.BookingItems.Dtos;
using Sales.Application.Bookings.Itineraries;
using Sales.Application.Bookings.Pricing;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Application.Commands;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.BookingItems.Commands;

/// <summary>
/// Quita costos del snapshot del paquete (sus días de esta línea). Cascada local: jamás toca
/// `catalog` ni la plantilla. Marca la línea como modificada. Con <see
/// cref="RemoveBookingItemCostsCommand.RecalculatePrice"/> (default) lo retirado se descuenta
/// del precio unitario congelado y del total. La respuesta incluye por costo retirado el total
/// y el descuento por pax aplicado (par total/por-pax siempre junto).
/// </summary>
public sealed record RemoveBookingItemCostsCommand(
    Guid BookingId,
    Guid Id,
    IReadOnlyList<Guid> CostIds,
    bool RecalculatePrice = true
) : IRequest<BookingItemResponse>;

public sealed class RemoveBookingItemCostsValidator
    : AbstractValidator<RemoveBookingItemCostsCommand>
{
    public RemoveBookingItemCostsValidator()
    {
        RuleFor(x => x.BookingId).NotEmpty();
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.CostIds).NotEmpty().WithMessage("Hay que indicar al menos un costo.");
    }
}

public sealed class RemoveBookingItemCostsHandler(
    IUnitOfWork uow,
    IValidator<RemoveBookingItemCostsCommand> validator,
    IBookingRepository bookings,
    IBookingItemRepository bookingItems,
    IBookingItineraryRepository days,
    IBookingItineraryCostRepository dayCosts,
    ICurrencyConversionService currencyConversion,
    BookingPriceExplainer explainer
) : CommandHandler<RemoveBookingItemCostsCommand, BookingItemResponse>(uow, validator)
{
    protected override async Task<BookingItemResponse> Execute(
        RemoveBookingItemCostsCommand request,
        CancellationToken ct
    )
    {
        var booking = await BookingItineraryAccess.EditableBookingAsync(
            bookings,
            request.BookingId,
            ct
        );

        var entity = await bookingItems.FindByIdAsync(request.Id, ct);
        if (entity is null || entity.BookingId != booking.Id)
            throw new NotFoundException($"Línea con Id '{request.Id}' no encontrada.");

        var itemDays = await days.ListByItemAsync(entity.Id, ct);
        var dayIds = itemDays.Select(x => x.Id).ToHashSet();
        var costs = await dayCosts.ListByItineraryIdsAsync([.. dayIds], ct);
        var doomed = costs
            .Where(x => dayIds.Contains(x.BookingItineraryId) && request.CostIds.Contains(x.Id))
            .ToList();
        if (doomed.Count == 0)
            throw new NotFoundException("Esos costos no están en el paquete de esta línea.");

        foreach (var cost in doomed)
            dayCosts.Remove(cost);
        foreach (var day in itemDays.Where(x => doomed.Any(c => c.BookingItineraryId == x.Id)))
            day.MarkEdited();

        var previousSubtotal = entity.Subtotal;
        if (request.RecalculatePrice)
        {
            var discount = await RemovedShareAsync(entity, booking.MainCurrency, doomed, ct);
            if (discount > 0)
                entity.ApplyRecalculation(
                    discount,
                    $"recálculo: −{discount:0.00} {booking.MainCurrency} (costo retirado)"
                );
            else
                entity.MarkCustomized("costo retirado del paquete");
        }
        else
        {
            entity.MarkCustomized("costo retirado del paquete");
        }

        booking.RecalculateTotal(booking.TotalAmount - previousSubtotal + entity.Subtotal);

        var breakdown = await explainer.ExplainAsync(
            entity,
            booking.MainCurrency,
            ct,
            doomed.Select(x => x.Id).ToList()
        );
        return entity.ToResponse(priceBreakdown: breakdown);
    }

    /// <summary>
    /// Parte de lo retirado que corresponde a un pax, en la moneda principal: siempre el total
    /// de línea ÷ pax, sea cual sea la unidad comercial; otra moneda se convierte con la tasa.
    /// </summary>
    private async Task<decimal> RemovedShareAsync(
        BookingItem entity,
        string mainCurrency,
        IReadOnlyCollection<BookingItineraryCost> doomed,
        CancellationToken ct
    )
    {
        var priced = doomed.Where(x => x.UnitPrice.HasValue && x.CurrencyId.HasValue).ToList();
        if (priced.Count == 0)
            return 0m;

        var codes = await uow.Query<Currency>()
            .AsNoTracking()
            .Where(x => priced.Select(c => c.CurrencyId!.Value).Distinct().Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.Code, ct);
        var mainCurrencyId = await uow.Query<Currency>()
            .AsNoTracking()
            .Where(x => x.Code == mainCurrency)
            .Select(x => x.Id)
            .SingleOrDefaultAsync(ct);

        var share = 0m;
        foreach (var cost in priced)
        {
            var perPax = cost.PerPaxShare(entity.Quantity);
            if (perPax == 0m)
                continue;

            if (!codes.TryGetValue(cost.CurrencyId!.Value, out var code))
                continue;
            if (string.Equals(code, mainCurrency, StringComparison.OrdinalIgnoreCase))
            {
                share += perPax;
                continue;
            }

            var converted = await currencyConversion.ConvertAsync(
                perPax,
                cost.CurrencyId!.Value,
                mainCurrencyId,
                entity.RateDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
                sourceCurrencyCode: code,
                targetCurrencyCode: mainCurrency,
                ct: ct
            );
            share += converted.ConvertedAmount;
        }

        return Math.Round(share, 2);
    }
}
