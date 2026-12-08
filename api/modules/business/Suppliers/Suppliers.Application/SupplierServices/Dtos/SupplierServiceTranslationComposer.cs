using Catalog.Domain.I18n;
using I18n.Application.EntityTranslations;
using I18n.Domain.Translatable;
using MediatR;

namespace Suppliers.Application.SupplierServices.Dtos;

public static class SupplierServiceTranslationComposer
{
    private const string NameField = "name";

    public static async Task<IReadOnlyDictionary<Guid, string>> LoadServiceNamesAsync(
        ISender sender,
        IReadOnlyCollection<Guid> serviceIds,
        CancellationToken ct
    )
    {
        if (serviceIds.Count == 0)
            return new Dictionary<Guid, string>();

        var rows = await sender.Send(
            new GetEntityTranslationsByEntityIdsQuery
            {
                EntityTypes = [CatalogEntityTypes.Service],
                EntityIds = serviceIds.Distinct().ToList(),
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
}
