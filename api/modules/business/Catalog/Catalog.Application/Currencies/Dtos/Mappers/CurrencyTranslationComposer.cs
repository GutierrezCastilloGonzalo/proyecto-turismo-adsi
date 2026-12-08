using Catalog.Domain.I18n;
using I18n.Application.EntityTranslations;
using I18n.Domain.Translatable;
using MediatR;

namespace Catalog.Application.Currencies.Dtos;

/// <summary>
/// Resuelve el nombre de un lote de monedas en AdminLocale con UNA sola query, no una por fila.
/// Contraparte de ServiceTranslationComposer para catalog.currencies.
/// </summary>
public static class CurrencyTranslationComposer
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
                EntityTypes = [CatalogEntityTypes.Currency],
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

    public static CurrencyResponse Compose(
        this CurrencyResponse response,
        IReadOnlyDictionary<Guid, string> names
    ) => names.TryGetValue(response.Id, out var name) ? response.WithText(name) : response;
}
