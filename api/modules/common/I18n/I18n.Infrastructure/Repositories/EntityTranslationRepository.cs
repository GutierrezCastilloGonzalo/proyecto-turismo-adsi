using System.Linq.Expressions;
using I18n.Domain.Entities;
using I18n.Domain.Repositories;
using I18n.Domain.Translatable;
using Microsoft.EntityFrameworkCore;
using Setup.Infrastructure.Repositories;

namespace I18n.Infrastructure.Repositories;

public class EntityTranslationRepository(DbContext context)
    : EntityRepository<EntityTranslation>(context),
        IEntityTranslationRepository
{
    protected override Expression<Func<EntityTranslation, string?>>[] SearchProperties =>
        [e => e.EntityType, e => e.Locale, e => e.Field, e => e.Value];

    protected override Dictionary<
        string,
        Expression<Func<EntityTranslation, object?>>
    > SortFields =>
        new()
        {
            ["entityType"] = e => e.EntityType,
            ["locale"] = e => e.Locale,
            ["field"] = e => e.Field,
            ["entityId"] = e => e.EntityId,
            ["isActive"] = e => e.IsActive,
            ["createdAt"] = e => e.CreatedAt,
        };

    /// <summary>
    /// Normaliza un locale a su forma canónica del registry. Si no está declarado se devuelve
    /// trimeado, de modo que la consulta simplemente no encuentre nada en vez de fallar.
    /// </summary>
    private static string Normalize(string locale) =>
        TranslatableRegistry.CanonicalLocale(locale) ?? locale.Trim();

    public Task<EntityTranslation?> FindAsync(
        string entityType,
        Guid entityId,
        string locale,
        string field,
        CancellationToken ct = default
    )
    {
        var type = entityType.Trim();
        var loc = Normalize(locale);
        var fld = field.Trim().ToLower();
        return Query()
            .Where(e => e.IsActive)
            .FirstOrDefaultAsync(
                e =>
                    e.EntityType == type
                    && e.EntityId == entityId
                    && e.Locale == loc
                    && e.Field.ToLower() == fld,
                ct
            );
    }

    public Task<List<EntityTranslation>> FindForEntityAsync(
        string entityType,
        Guid entityId,
        string? locale = null,
        CancellationToken ct = default
    )
    {
        var type = entityType.Trim();
        var q = Query().Where(e => e.IsActive && e.EntityType == type && e.EntityId == entityId);

        if (!string.IsNullOrWhiteSpace(locale))
        {
            var loc = Normalize(locale);
            q = q.Where(e => e.Locale == loc);
        }

        return q.ToListAsync(ct);
    }

    public Task<List<EntityTranslation>> FindForEntitiesAsync(
        IReadOnlyCollection<string> entityTypes,
        IReadOnlyCollection<Guid> entityIds,
        IReadOnlyCollection<string>? locales = null,
        CancellationToken ct = default
    )
    {
        if (entityTypes.Count == 0 || entityIds.Count == 0)
            return Task.FromResult(new List<EntityTranslation>());

        var types = entityTypes.Select(t => t.Trim()).Distinct().ToList();
        var q = Query()
            .Where(e =>
                e.IsActive && types.Contains(e.EntityType) && entityIds.Contains(e.EntityId)
            );

        if (locales is { Count: > 0 })
        {
            var normalized = locales
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .Select(Normalize)
                .Distinct()
                .ToList();
            if (normalized.Count > 0)
                q = q.Where(e => normalized.Contains(e.Locale));
        }

        return q.OrderBy(e => e.EntityId)
            .ThenBy(e => e.Locale)
            .ThenBy(e => e.Field)
            .ToListAsync(ct);
    }

    public async Task<int> DeleteForEntityAsync(
        string entityType,
        Guid entityId,
        CancellationToken ct = default
    )
    {
        if (string.IsNullOrWhiteSpace(entityType) || entityId == Guid.Empty)
            return 0;

        var type = entityType.Trim();
        var set = Context.Set<EntityTranslation>();
        // Materializar + RemoveRange en vez de ExecuteDeleteAsync: así el borrado queda dentro
        // del SaveChanges del UnitOfWork y participa de la transacción del command handler.
        // Sin filtro de IsActive: el borrado en cascada debe alcanzar también a las archivadas.
        var rows = await set.Where(e => e.EntityType == type && e.EntityId == entityId)
            .ToListAsync(ct);

        if (rows.Count == 0)
            return 0;

        set.RemoveRange(rows);
        return rows.Count;
    }

    public async Task<int> DeleteForEntitiesAsync(
        string entityType,
        IReadOnlyCollection<Guid> entityIds,
        CancellationToken ct = default
    )
    {
        if (string.IsNullOrWhiteSpace(entityType) || entityIds.Count == 0)
            return 0;

        var type = entityType.Trim();
        var ids = entityIds.Where(id => id != Guid.Empty).Distinct().ToList();
        if (ids.Count == 0)
            return 0;

        var set = Context.Set<EntityTranslation>();
        var rows = await set.Where(e => e.EntityType == type && ids.Contains(e.EntityId))
            .ToListAsync(ct);

        if (rows.Count == 0)
            return 0;

        set.RemoveRange(rows);
        return rows.Count;
    }
}
