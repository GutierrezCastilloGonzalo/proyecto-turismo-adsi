using Catalog.Domain.I18n;
using I18n.Application.EntityTranslations;
using I18n.Domain.Repositories;
using I18n.Domain.Translatable;
using MediatR;

namespace Catalog.Application.TourImages.Dtos;

/// <summary>
/// Resuelve el alt de un lote de imágenes en AdminLocale con UNA sola query, no una por fila. Es la
/// contraparte de que catalog.tour_images no tenga columnas de texto.
/// <para>
/// Hay dos cargadores por una razón concreta: las <b>consultas</b> pasan por ISender, igual que
/// ItineraryTranslationComposer; el comando de reordenamiento no puede, porque CommandHandler
/// prohíbe ISender.Send dentro de un handler de escritura, así que lee por el repositorio. El
/// resultado y la composición son idénticos.
/// </para>
/// </summary>
public static class TourImageTranslationComposer
{
    private const string AltTextField = "altText";

    public static async Task<IReadOnlyDictionary<Guid, string?>> LoadAsync(
        ISender sender,
        IReadOnlyCollection<Guid> imageIds,
        CancellationToken ct
    )
    {
        if (imageIds.Count == 0)
            return new Dictionary<Guid, string?>();

        var rows = await sender.Send(
            new GetEntityTranslationsByEntityIdsQuery
            {
                EntityTypes = [CatalogEntityTypes.TourImage],
                EntityIds = imageIds.Distinct().ToList(),
                Locales = [TranslatableRegistry.AdminLocale],
                Fields = [AltTextField],
            },
            ct
        );

        return ToAltTextMap(rows, r => r.Field, r => r.EntityId, r => r.Value);
    }

    public static async Task<IReadOnlyDictionary<Guid, string?>> LoadAsync(
        IEntityTranslationRepository translations,
        IReadOnlyCollection<Guid> imageIds,
        CancellationToken ct
    )
    {
        if (imageIds.Count == 0)
            return new Dictionary<Guid, string?>();

        var rows = await translations.FindForEntitiesAsync(
            [CatalogEntityTypes.TourImage],
            imageIds.Distinct().ToList(),
            [TranslatableRegistry.AdminLocale],
            ct
        );

        return ToAltTextMap(rows, r => r.Field, r => r.EntityId, r => r.Value);
    }

    /// <summary>
    /// La cola común de los dos cargadores. Existe porque las dos vías traen filas de tipos
    /// distintos —EntityTranslationResponse desde la query, EntityTranslation desde el
    /// repositorio— con la misma forma: los selectores puentean esa diferencia sin que la regla
    /// de composición viva duplicada.
    /// </summary>
    private static IReadOnlyDictionary<Guid, string?> ToAltTextMap<T>(
        IEnumerable<T> rows,
        Func<T, string> field,
        Func<T, Guid> entityId,
        Func<T, string> value
    ) =>
        rows.Where(r => string.Equals(field(r), AltTextField, StringComparison.OrdinalIgnoreCase))
            .GroupBy(entityId)
            .ToDictionary(g => g.Key, g => (string?)value(g.First()));

    public static TourImageResponse Compose(
        this TourImageResponse response,
        IReadOnlyDictionary<Guid, string?> texts
    ) => texts.TryGetValue(response.Id, out var alt) ? response.WithAltText(alt) : response;
}
