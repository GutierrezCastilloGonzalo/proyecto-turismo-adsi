using Catalog.Domain.I18n;
using I18n.Application.EntityTranslations;
using I18n.Domain.Translatable;
using MediatR;

namespace Catalog.Application.Tags.Dtos;

/// <summary>
/// Resuelve el nombre de un lote de tags en AdminLocale con UNA sola query, no una por fila.
/// Es la contraparte de que catalog.tags no tenga columnas de texto (spec i18n §6).
/// </summary>
public static class TagTranslationComposer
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
                EntityTypes = [CatalogEntityTypes.Tag],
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

    public static TagResponse Compose(
        this TagResponse response,
        IReadOnlyDictionary<Guid, string> names
    ) => names.TryGetValue(response.Id, out var name) ? response.WithText(name) : response;
}
