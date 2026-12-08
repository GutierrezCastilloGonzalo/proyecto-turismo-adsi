using I18n.Domain.Entities;
using I18n.Domain.Repositories;
using I18n.Domain.Translatable;

namespace Sales.Application;

/// <summary>
/// Nombres de catálogo en el idioma de la cotización, con fallback: primero el locale pedido,
/// luego el del panel (<see cref="TranslatableRegistry.AdminLocale"/>), y si tampoco, cualquier
/// locale que exista. Lo que se congela en una línea (nombre del tour, etiqueta de variante, y en
/// fase B el itinerario) pasa por acá para no quedar en códigos crudos.
/// </summary>
public static class BookingTextResolver
{
    public delegate Task<List<EntityTranslation>> Finder(
        IReadOnlyCollection<string> entityTypes,
        IReadOnlyCollection<Guid> entityIds,
        IReadOnlyCollection<string>? locales,
        CancellationToken ct
    );

    /// <summary>Un valor por entidad para <paramref name="field"/>; ausente si no hay texto en ningún locale.</summary>
    public static async Task<IReadOnlyDictionary<Guid, string>> ResolveAsync(
        Finder find,
        string entityType,
        IReadOnlyCollection<Guid> ids,
        string field,
        string preferredLocale,
        CancellationToken ct
    )
    {
        var result = new Dictionary<Guid, string>();
        if (ids.Count == 0)
            return result;

        // Un idioma de cotización que no esté declarado en el registro (o vacío) cae directo al admin.
        var preferred =
            TranslatableRegistry.CanonicalLocale(preferredLocale)
            ?? TranslatableRegistry.AdminLocale;
        var admin = TranslatableRegistry.AdminLocale;

        // Primer intento: preferido y admin en una sola consulta; se elige por prioridad.
        var found = await find([entityType], ids, [preferred, admin], ct);
        Pick(result, found, field, [preferred, admin]);

        var missing = ids.Where(id => !result.ContainsKey(id)).Distinct().ToList();
        if (missing.Count == 0)
            return result;

        // Segundo intento: lo que haya, en el locale que sea.
        var any = await find([entityType], missing, null, ct);
        Pick(result, any, field, []);

        return result;
    }

    private static void Pick(
        Dictionary<Guid, string> into,
        IEnumerable<EntityTranslation> rows,
        string field,
        IReadOnlyList<string> priority
    )
    {
        var candidates = rows.Where(x =>
            x.IsActive && x.Field == field && !string.IsNullOrWhiteSpace(x.Value)
        );

        foreach (var group in candidates.GroupBy(x => x.EntityId))
        {
            if (into.ContainsKey(group.Key))
                continue;

            var best = group
                .OrderBy(x =>
                {
                    var i = priority
                        .Select((l, idx) => (l, idx))
                        .FirstOrDefault(p =>
                            string.Equals(p.l, x.Locale, StringComparison.OrdinalIgnoreCase)
                        );
                    return i.l is null ? int.MaxValue : i.idx;
                })
                .ThenBy(x => x.Locale, StringComparer.Ordinal)
                .First();

            into[group.Key] = best.Value.Trim();
        }
    }

    /// <summary>Adaptador para pasar el repositorio real como <see cref="Finder"/>.</summary>
    public static Finder From(IEntityTranslationRepository repository) =>
        (types, ids, locales, ct) => repository.FindForEntitiesAsync(types, ids, locales, ct);
}
