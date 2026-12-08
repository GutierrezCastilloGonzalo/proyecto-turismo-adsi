using I18n.Application.EntityTranslations;
using I18n.Domain.Translatable;
using MediatR;
using Pricing.Domain.I18n;

namespace Pricing.Application.Variants.Dtos;

/// <summary>
/// Los ejes y sus valores solo guardan un código estable; el nombre que ve el asesor vive en
/// i18n.entity_translations. Esto lo trae en una sola consulta para un lote de ids, en vez de
/// dejar que cada respuesta muestre la constante en mayúsculas.
/// </summary>
public static class VariantTranslationComposer
{
    private const string NameField = "name";

    public static Task<IReadOnlyDictionary<Guid, string>> LoadAttributeNamesAsync(
        ISender sender,
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct
    ) => LoadAsync(sender, PricingEntityTypes.VariantAttribute, ids, ct);

    public static Task<IReadOnlyDictionary<Guid, string>> LoadValueNamesAsync(
        ISender sender,
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct
    ) => LoadAsync(sender, PricingEntityTypes.VariantAttributeValue, ids, ct);

    private static async Task<IReadOnlyDictionary<Guid, string>> LoadAsync(
        ISender sender,
        string entityType,
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct
    )
    {
        if (ids.Count == 0)
            return new Dictionary<Guid, string>();

        var rows = await sender.Send(
            new GetEntityTranslationsByEntityIdsQuery
            {
                EntityTypes = [entityType],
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

    public static string? NameOrNull(this IReadOnlyDictionary<Guid, string> names, Guid id) =>
        names.TryGetValue(id, out var name) ? name : null;
}
