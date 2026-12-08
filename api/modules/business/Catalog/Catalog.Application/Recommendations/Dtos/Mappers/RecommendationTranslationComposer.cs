using Catalog.Domain.I18n;
using I18n.Application.EntityTranslations;
using I18n.Domain.Translatable;
using MediatR;

namespace Catalog.Application.Recommendations.Dtos;

/// <summary>
/// Resuelve el nombre de un lote de recomendaciones en AdminLocale con UNA sola query, no una por fila.
/// Es la contraparte de que catalog.recommendations no tenga columnas de texto (spec i18n §6).
/// </summary>
public static class RecommendationTranslationComposer
{
    private const string NameField = "name";

    public static async Task<IReadOnlyDictionary<Guid, string>> LoadAsync(
        ISender sender,
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct
    )
    {
        if (ids.Count == 0)
            return new Dictionary<Guid, string>();

        var rows = await sender.Send(
            new GetEntityTranslationsByEntityIdsQuery
            {
                EntityTypes = [CatalogEntityTypes.Recommendation],
                EntityIds = ids.Distinct().ToList(),
                Locales = [TranslatableRegistry.AdminLocale],
                Fields = [NameField],
            },
            ct
        );

        var result = new Dictionary<Guid, string>();
        foreach (var row in rows)
        {
            if (string.Equals(row.Field, NameField, StringComparison.OrdinalIgnoreCase))
                result[row.EntityId] = row.Value;
        }

        return result;
    }

    public static RecommendationResponse Compose(
        this RecommendationResponse response,
        IReadOnlyDictionary<Guid, string> names
    ) => names.TryGetValue(response.Id, out var name) ? response.WithText(name) : response;
}
