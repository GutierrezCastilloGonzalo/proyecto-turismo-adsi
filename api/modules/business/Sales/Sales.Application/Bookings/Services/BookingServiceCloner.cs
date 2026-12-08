using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using Sales.Application.BookingItems.Dtos;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;

namespace Sales.Application.Bookings.Services;

/// <summary>
/// Copia los servicios incluidos y no incluidos de un tour al conjunto de la cotización
/// cuando se agrega una línea de tour, y los quita cuando se quita la línea.
/// La copia congela el nombre en el idioma de la cotización con fallback; la plantilla no se toca.
/// </summary>
public sealed class BookingServiceCloner(
    IBookingServiceRepository servicesRepo,
    ITourServiceRepository tourServices,
    ILanguageRepository languages,
    SaleTextFreezer freezer
)
{
    private const string NameField = "name";

    public async Task<IReadOnlyList<MissingTranslation>> CloneForItemAsync(
        Booking booking,
        BookingItem item,
        CancellationToken ct
    )
    {
        var template = await tourServices.FindByTourAsync(item.TourId, ct);
        if (template.Count == 0)
            return [];

        var locale = (await languages.FindByIdAsync(booking.LanguageId, ct))?.Code ?? "";
        var serviceIds = template.Select(x => x.ServiceId).Distinct().ToList();

        var frozenNames = await freezer.FreezeAsync(
            CatalogEntityTypes.Service,
            serviceIds,
            NameField,
            locale,
            ct
        );
        var names = frozenNames.Values;

        var startOrder = await servicesRepo.MaxOrderAsync(booking.Id, ct) + 1;
        var ordered = template.OrderBy(x => x.SortOrder).ToList();

        for (var i = 0; i < ordered.Count; i++)
        {
            var source = ordered[i];
            var serviceName =
                names.GetValueOrDefault(source.ServiceId)
                ?? $"Servicio {source.ServiceId.ToString()[..8]}";
            var entity = BookingService.ForTour(
                booking.Id,
                item.Id,
                source.ServiceId,
                serviceName,
                source.IsIncluded,
                startOrder + i
            );
            servicesRepo.Add(entity);
        }

        return frozenNames.Missing;
    }

    public async Task RemoveForItemAsync(Guid bookingId, Guid bookingItemId, CancellationToken ct)
    {
        var all = await servicesRepo.ListByItemAsync(bookingItemId, ct);
        foreach (var svc in all)
            servicesRepo.Remove(svc);
    }

    public async Task ReassignItemAsync(Guid fromItemId, Guid toItemId, CancellationToken ct)
    {
        var all = await servicesRepo.ListByItemAsync(fromItemId, ct);
        foreach (var svc in all)
            svc.ReassignBookingItem(toItemId);
    }
}
