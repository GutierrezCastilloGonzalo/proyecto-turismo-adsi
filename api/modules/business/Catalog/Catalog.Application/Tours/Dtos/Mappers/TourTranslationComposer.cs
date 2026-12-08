using Catalog.Domain.I18n;
using I18n.Application.EntityTranslations;
using I18n.Domain.Translatable;
using MediatR;

namespace Catalog.Application.Tours.Dtos;

/// <summary>
/// Resuelve el texto de un lote de tours en AdminLocale con UNA sola query, no una por fila.
/// Es la contraparte de que catalog.tours no tenga columnas de texto (spec i18n §6).
/// </summary>
public static class TourTranslationComposer
{
    private const string NameField = "name";
    private const string DescriptionField = "description";

    public static async Task<
        IReadOnlyDictionary<Guid, (string? Name, string? Description)>
    > LoadAsync(ISender sender, IReadOnlyCollection<Guid> tourIds, CancellationToken ct)
    {
        if (tourIds.Count == 0)
            return new Dictionary<Guid, (string?, string?)>();

        var rows = await sender.Send(
            new GetEntityTranslationsByEntityIdsQuery
            {
                EntityTypes = [CatalogEntityTypes.Tour],
                EntityIds = tourIds.Distinct().ToList(),
                Locales = [TranslatableRegistry.AdminLocale],
                Fields = [NameField, DescriptionField],
            },
            ct
        );

        var result = new Dictionary<Guid, (string? Name, string? Description)>();
        foreach (var row in rows)
        {
            result.TryGetValue(row.EntityId, out var current);
            if (string.Equals(row.Field, NameField, StringComparison.OrdinalIgnoreCase))
                current.Name = row.Value;
            else if (string.Equals(row.Field, DescriptionField, StringComparison.OrdinalIgnoreCase))
                current.Description = row.Value;
            result[row.EntityId] = current;
        }

        return result;
    }

    public static TourResponse Compose(
        this TourResponse response,
        IReadOnlyDictionary<Guid, (string? Name, string? Description)> texts
    ) =>
        texts.TryGetValue(response.Id, out var text)
            ? response.WithText(text.Name, text.Description)
            : response;
}
