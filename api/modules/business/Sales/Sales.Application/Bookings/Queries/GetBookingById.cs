using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Pricing.Domain.Entities;
using Sales.Application.BookingItems.Dtos;
using Sales.Application.Bookings.Dtos;
using Sales.Domain.Repositories;
using Setup.Application.Common;
using Setup.Domain.Exceptions;

namespace Sales.Application.Bookings.Queries;

public sealed record GetBookingByIdQuery(Guid Id) : IRequest<BookingResponse>;

public sealed class GetBookingByIdQueryHandler(
    IUnitOfWork uow,
    IBookingRepository bookings,
    IBookingItemRepository bookingItems,
    ILanguageRepository languages,
    SaleTextFreezer freezer,
    Bookings.Pricing.BookingPriceExplainer explainer
) : IRequestHandler<GetBookingByIdQuery, BookingResponse>
{
    private const string VariantAttributeValueEntityType = "VariantAttributeValue";
    private const string NameField = "name";

    public async Task<BookingResponse> Handle(GetBookingByIdQuery request, CancellationToken ct)
    {
        var entity = await bookings.FindByIdAsync(request.Id, ct);
        if (entity is null)
            throw new NotFoundException($"Reserva con Id '{request.Id}' no encontrada.");

        var missingByItem = await MissingByItemAsync(entity.Id, entity.LanguageId, ct);

        return await BookingResponseComposer.ComposeAsync(
            entity,
            entity.Customer?.Person?.DisplayName,
            entity.Seller?.Person?.DisplayName,
            entity.Language?.Name ?? string.Empty,
            bookingItems,
            ct,
            missingByItem: missingByItem,
            explainer: explainer
        );
    }

    /// <summary>
    /// Qué textos congelados siguen sin traducción en el idioma de la venta, por línea.
    /// Sólo lectura para banners: no cambia el snapshot.
    /// </summary>
    private async Task<Dictionary<Guid, IReadOnlyList<MissingTranslation>>> MissingByItemAsync(
        Guid bookingId,
        Guid languageId,
        CancellationToken ct
    )
    {
        var result = new Dictionary<Guid, IReadOnlyList<MissingTranslation>>();
        var items = await bookingItems.ListByBookingIdAsync(bookingId, ct);
        if (items.Count == 0)
            return result;

        var language = await languages.FindByIdAsync(languageId, ct);
        var locale = language?.Code ?? string.Empty;

        var tourIds = items.Select(x => x.TourId).Distinct().ToList();
        var tourFrozen = await freezer.FreezeAsync(
            CatalogEntityTypes.Tour,
            tourIds,
            NameField,
            locale,
            ct
        );

        var variantIds = items
            .Where(x => x.TourVariantId.HasValue)
            .Select(x => x.TourVariantId!.Value)
            .Distinct()
            .ToList();
        var valueIds = await uow.Query<TourVariantValue>()
            .AsNoTracking()
            .Where(x => variantIds.Contains(x.TourVariantId))
            .Select(x => new { x.TourVariantId, x.TourAttributeValueId })
            .ToListAsync(ct);
        var frozenValues = await freezer.FreezeAsync(
            VariantAttributeValueEntityType,
            valueIds.Select(x => x.TourAttributeValueId).Distinct().ToList(),
            NameField,
            locale,
            ct
        );

        foreach (var item in items)
        {
            var missing = tourFrozen
                .Missing.Where(x => x.EntityId == item.TourId)
                .Concat(
                    frozenValues.Missing.Where(x =>
                        valueIds.Any(v =>
                            v.TourVariantId == item.TourVariantId
                            && v.TourAttributeValueId == x.EntityId
                        )
                    )
                )
                .ToList();
            if (missing.Count > 0)
                result[item.Id] = missing;
        }

        return result;
    }
}
