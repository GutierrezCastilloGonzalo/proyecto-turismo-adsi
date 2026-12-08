using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using Sales.Application.BookingItems.Dtos;
using Sales.Domain.Entities;
using Sales.Domain.Repositories;

namespace Sales.Application.Bookings.Recommendations;

/// <summary>
/// Copia las recomendaciones de un tour al conjunto de la cotización
/// cuando se agrega una línea de tour, y las quita cuando se quita la línea.
/// La copia congela el texto en el idioma de la cotización con fallback; la plantilla no se toca.
/// </summary>
public sealed class BookingRecommendationCloner(
    IBookingRecommendationRepository recommendationsRepo,
    ITourRecommendationRepository tourRecommendations,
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
        var template = await tourRecommendations.FindByTourAsync(item.TourId, ct);
        if (template.Count == 0)
            return [];

        var locale = (await languages.FindByIdAsync(booking.LanguageId, ct))?.Code ?? "";
        var recIds = template.Select(x => x.RecommendationId).Distinct().ToList();

        var frozenTexts = await freezer.FreezeAsync(
            CatalogEntityTypes.Recommendation,
            recIds,
            NameField,
            locale,
            ct
        );
        var texts = frozenTexts.Values;

        var startOrder = await recommendationsRepo.MaxOrderAsync(booking.Id, ct) + 1;
        for (var i = 0; i < template.Count; i++)
        {
            var source = template[i];
            var recText =
                texts.GetValueOrDefault(source.RecommendationId)
                ?? $"Recomendación {source.RecommendationId.ToString()[..8]}";
            var entity = BookingRecommendation.ForTour(
                booking.Id,
                item.Id,
                source.RecommendationId,
                recText,
                startOrder + i
            );
            recommendationsRepo.Add(entity);
        }

        return frozenTexts.Missing;
    }

    public async Task RemoveForItemAsync(Guid bookingId, Guid bookingItemId, CancellationToken ct)
    {
        var all = await recommendationsRepo.ListByItemAsync(bookingItemId, ct);
        foreach (var rec in all)
            recommendationsRepo.Remove(rec);
    }

    public async Task ReassignItemAsync(Guid fromItemId, Guid toItemId, CancellationToken ct)
    {
        var all = await recommendationsRepo.ListByItemAsync(fromItemId, ct);
        foreach (var rec in all)
            rec.ReassignBookingItem(toItemId);
    }
}
