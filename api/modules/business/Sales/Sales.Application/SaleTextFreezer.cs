using I18n.Domain.Repositories;
using I18n.Domain.Translatable;
using Sales.Application.BookingItems.Dtos;

namespace Sales.Application;

/// <summary>
/// Punto único de congelado de textos de venta: resuelve en el idioma pedido con fallback
/// preferido → español → cualquiera, y reporta qué faltó (para banners del admin).
/// Reemplaza las llamadas sueltas a <see cref="BookingTextResolver"/> en alta de línea y clonado.
/// </summary>
public sealed class SaleTextFreezer(IEntityTranslationRepository translations)
{
    public const string SpanishLocale = "es";

    public async Task<FrozenTexts> FreezeAsync(
        string entityType,
        IReadOnlyCollection<Guid> ids,
        string field,
        string preferredLocale,
        CancellationToken ct
    )
    {
        var values = new Dictionary<Guid, string>();
        var missing = new List<MissingTranslation>();
        if (ids.Count == 0)
            return new FrozenTexts(values, missing);

        var preferred = TranslatableRegistry.CanonicalLocale(preferredLocale) ?? SpanishLocale;
        var ordered = new[] { preferred, SpanishLocale }
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var rows = await translations.FindForEntitiesAsync([entityType], ids, ordered, ct);
        Pick(values, missing, rows, entityType, field, preferred);

        var pending = ids.Where(id => !values.ContainsKey(id)).Distinct().ToList();
        if (pending.Count == 0)
            return new FrozenTexts(values, missing);

        var any = await translations.FindForEntitiesAsync([entityType], pending, null, ct);
        Pick(values, missing, any, entityType, field, preferred);

        return new FrozenTexts(values, missing);
    }

    private static void Pick(
        Dictionary<Guid, string> values,
        List<MissingTranslation> missing,
        IEnumerable<I18n.Domain.Entities.EntityTranslation> rows,
        string entityType,
        string field,
        string preferred
    )
    {
        var candidates = rows.Where(x =>
            x.IsActive && x.Field == field && !string.IsNullOrWhiteSpace(x.Value)
        );

        foreach (var group in candidates.GroupBy(x => x.EntityId))
        {
            if (values.ContainsKey(group.Key))
                continue;

            var best = group
                .OrderBy(x =>
                    string.Equals(x.Locale, preferred, StringComparison.OrdinalIgnoreCase) ? 0
                    : string.Equals(x.Locale, SpanishLocale, StringComparison.OrdinalIgnoreCase) ? 1
                    : 2
                )
                .ThenBy(x => x.Locale, StringComparer.Ordinal)
                .First();

            values[group.Key] = best.Value.Trim();
            if (!string.Equals(best.Locale, preferred, StringComparison.OrdinalIgnoreCase))
                missing.Add(
                    new MissingTranslation(entityType, group.Key, field, preferred, best.Locale)
                );
        }
    }
}

public sealed record FrozenTexts(
    IReadOnlyDictionary<Guid, string> Values,
    IReadOnlyList<MissingTranslation> Missing
);
