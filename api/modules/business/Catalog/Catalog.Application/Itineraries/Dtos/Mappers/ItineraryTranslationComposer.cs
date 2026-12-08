using Catalog.Domain.I18n;
using I18n.Application.EntityTranslations;
using I18n.Domain.Translatable;
using MediatR;

namespace Catalog.Application.Itineraries.Dtos;

/// <summary>
/// Resuelve el texto de un lote de itinerarios en AdminLocale con UNA sola query, no una por
/// fila. Es la contraparte de que catalog.itineraries no tenga columnas de texto.
/// Ojo: los campos son title/description, no name/description como en Tour.
/// </summary>
public static class ItineraryTranslationComposer
{
    private const string TitleField = "title";
    private const string DescriptionField = "description";

    public static async Task<
        IReadOnlyDictionary<Guid, (string? Title, string? Description)>
    > LoadAsync(ISender sender, IReadOnlyCollection<Guid> itineraryIds, CancellationToken ct)
    {
        if (itineraryIds.Count == 0)
            return new Dictionary<Guid, (string?, string?)>();

        var rows = await sender.Send(
            new GetEntityTranslationsByEntityIdsQuery
            {
                EntityTypes = [CatalogEntityTypes.Itinerary],
                EntityIds = itineraryIds.Distinct().ToList(),
                Locales = [TranslatableRegistry.AdminLocale],
                Fields = [TitleField, DescriptionField],
            },
            ct
        );

        var result = new Dictionary<Guid, (string? Title, string? Description)>();
        foreach (var row in rows)
        {
            result.TryGetValue(row.EntityId, out var current);
            if (string.Equals(row.Field, TitleField, StringComparison.OrdinalIgnoreCase))
                current.Title = row.Value;
            else if (string.Equals(row.Field, DescriptionField, StringComparison.OrdinalIgnoreCase))
                current.Description = row.Value;
            result[row.EntityId] = current;
        }

        return result;
    }

    public static ItineraryResponse Compose(
        this ItineraryResponse response,
        IReadOnlyDictionary<Guid, (string? Title, string? Description)> texts
    ) =>
        texts.TryGetValue(response.Id, out var text)
            ? response.WithText(text.Title, text.Description)
            : response;
}
