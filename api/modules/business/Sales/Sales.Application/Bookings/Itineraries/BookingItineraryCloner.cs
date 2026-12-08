using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using Sales.Application.BookingItems.Dtos;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;
using Setup.Application.Common;
using Suppliers.Domain.Repositories;

namespace Sales.Application.Bookings.Itineraries;

/// <summary>
/// Copia los días de un tour (título, relato y costos) al final del itinerario del paquete
/// cuando se agrega una línea de tour, y los quita renumerando cuando se quita la línea. La
/// copia va en el idioma de la cotización con fallback; la plantilla no se toca.
/// </summary>
public sealed class BookingItineraryCloner(
    IUnitOfWork uow,
    IBookingItineraryRepository days,
    IBookingItineraryCostRepository dayCosts,
    IItineraryRepository itineraries,
    IItineraryCostRepository itineraryCosts,
    ILanguageRepository languages,
    SaleTextFreezer freezer
)
{
    private const string TitleField = "title";
    private const string DescriptionField = "description";

    /// <summary>
    /// Copia los días del tour de <paramref name="item"/> al final del paquete. Devuelve los
    /// textos sin traducción en el idioma de la cotización (para reportarlos en la respuesta).
    /// </summary>
    public async Task<IReadOnlyList<MissingTranslation>> CloneForItemAsync(
        Booking booking,
        BookingItem item,
        CancellationToken ct
    )
    {
        var template = (await itineraries.FindByTourAsync(item.TourId, ct))
            .OrderBy(x => x.DayNumber)
            .ToList();
        if (template.Count == 0)
            return [];

        var locale = (await languages.FindByIdAsync(booking.LanguageId, ct))?.Code ?? "";
        var templateIds = template.Select(x => x.Id).ToList();
        var frozenTitles = await freezer.FreezeAsync(
            CatalogEntityTypes.Itinerary,
            templateIds,
            TitleField,
            locale,
            ct
        );
        var frozenDescriptions = await freezer.FreezeAsync(
            CatalogEntityTypes.Itinerary,
            templateIds,
            DescriptionField,
            locale,
            ct
        );
        var titles = frozenTitles.Values;
        var descriptions = frozenDescriptions.Values;
        var costsByDay = (await itineraryCosts.ListByItineraryIdsAsync(templateIds, ct))
            .GroupBy(c => c.ItineraryId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var start = await days.MaxDayAsync(booking.Id, ct) + 1;
        for (var i = 0; i < template.Count; i++)
        {
            var source = template[i];
            var day = new BookingItinerary(
                booking.Id,
                item.Id,
                start + i,
                titles.GetValueOrDefault(source.Id) ?? $"Día {source.DayNumber}",
                descriptions.GetValueOrDefault(source.Id),
                source.Id
            );
            days.Add(day);

            foreach (var cost in costsByDay.GetValueOrDefault(source.Id) ?? [])
                dayCosts.Add(
                    new BookingItineraryCost(
                        day.Id,
                        cost.ServiceId,
                        cost.SupplierId,
                        cost.BillingUnit,
                        // PER_PERSON se cotiza a los pax de la línea; el resto copia la
                        // cantidad de la plantilla (el asesor la ajusta en cotización).
                        cost.BillingUnit
                        == Suppliers.Domain.Entities.ItineraryCost.BillingUnits.PerPerson
                            ? item.Quantity
                            : cost.Quantity,
                        cost.UnitPrice,
                        cost.CurrencyId,
                        cost.Id
                    )
                );
        }

        return [.. frozenTitles.Missing, .. frozenDescriptions.Missing];
    }

    /// <summary>Quita los días que trajo la línea y cierra el hueco.</summary>
    public async Task RemoveForItemAsync(Guid bookingId, Guid bookingItemId, CancellationToken ct)
    {
        var all = await days.ListByBookingAsync(bookingId, ct);
        var doomed = all.Where(x => x.BookingItemId == bookingItemId).ToList();
        if (doomed.Count == 0)
            return;

        foreach (var day in doomed)
            days.Remove(day);

        await RenumberAsync(all.Where(x => x.BookingItemId != bookingItemId).ToList(), ct);
    }

    /// <summary>
    /// Reasigna los días de una línea eliminada hacia una línea hermana del mismo tour
    /// (evita borrar el itinerario compartido cuando aún quedan otras variantes del tour).
    /// </summary>
    public async Task ReassignItemAsync(
        Guid bookingId,
        Guid fromItemId,
        Guid toItemId,
        CancellationToken ct
    )
    {
        var all = await days.ListByBookingAsync(bookingId, ct);
        foreach (var day in all.Where(x => x.BookingItemId == fromItemId))
            day.ReassignBookingItem(toItemId);
    }

    /// <summary>
    /// Sincroniza la cantidad de todos los costos PER_PERSON del tour al total de pax
    /// sumando todas sus líneas en la reserva.
    /// </summary>
    public async Task SyncPerPersonQuantitiesAsync(
        Guid bookingId,
        IReadOnlyCollection<Guid> tourItemIds,
        int totalTourPax,
        CancellationToken ct
    )
    {
        if (tourItemIds.Count == 0 || totalTourPax <= 0)
            return;

        var all = await days.ListByBookingAsync(bookingId, ct);
        var dayIds = all.Where(x =>
                x.BookingItemId.HasValue && tourItemIds.Contains(x.BookingItemId.Value)
            )
            .Select(x => x.Id)
            .ToList();
        if (dayIds.Count == 0)
            return;

        var costs = await dayCosts.ListByItineraryIdsAsync(dayIds, ct);
        foreach (var cost in costs)
            cost.SyncPerPersonQuantity(totalTourPax);
    }

    /// <summary>
    /// Deja los días numerados 1..N en el orden dado. El índice único (reserva, día) no admite
    /// intercambios directos, así que primero se pasan a un valor temporal positivo fuera de
    /// rango (1_000_000 + i) y se guarda dentro de la transacción del handler; luego van a su
    /// número final.
    /// </summary>
    public async Task RenumberAsync(IReadOnlyList<BookingItinerary> ordered, CancellationToken ct)
    {
        if (!NeedsRenumber(ordered))
            return;

        for (var i = 0; i < ordered.Count; i++)
            ordered[i].SetDayNumber(TemporaryDay(i));
        await uow.SaveChangesAsync(ct);

        for (var i = 0; i < ordered.Count; i++)
            ordered[i].SetDayNumber(i + 1);
    }

    /// <summary>Ya están 1..N en ese orden: no hay nada que guardar.</summary>
    public static bool NeedsRenumber(IReadOnlyList<BookingItinerary> ordered) =>
        ordered.Where((d, i) => d.DayNumber != i + 1).Any();

    /// <summary>Rango temporal fuera de cualquier numeración real, y positivo por el CHECK.</summary>
    public static int TemporaryDay(int index) => 1_000_000 + index;
}
