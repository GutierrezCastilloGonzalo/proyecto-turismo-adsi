using System.Linq.Expressions;
using Catalog.Domain.Entities;
using Catalog.Domain.I18n;
using Catalog.Domain.Repositories;
using I18n.Domain.Entities;
using I18n.Domain.Translatable;
using Microsoft.EntityFrameworkCore;
using Setup.Domain.Pagination;
using Setup.Infrastructure.Repositories;

namespace Catalog.Infrastructure.Repositories;

/// <summary>
/// Recommendation no tiene columna de nombre, así que buscar y ordenar por nombre resuelven contra
/// i18n.entity_translations. Ambas filtran por AdminLocale y no por todos los locales: el listado
/// muestra 'es', y matchear el nombre en inglés se vería como un falso positivo en la grilla.
/// Mismo criterio que TourRepository, a propósito.
/// </summary>
public sealed class RecommendationRepository(DbContext context)
    : EntityRepository<Recommendation>(context),
        IRecommendationRepository
{
    private const string NameField = "name";

    // Campo propio y no el parámetro del constructor primario: usarlo directo en los miembros
    // dispara CS9107, y el CI corre con TreatWarningsAsErrors.
    private readonly DbContext _db = context;

    /// <summary>
    /// EXISTS correlacionado. Va acá y no en SearchProperties porque ApplySearch arma
    /// "prop != null &amp;&amp; prop.ToLower().Contains(term)", lo que emitiría la subconsulta dos veces.
    /// </summary>
    protected override IQueryable<Recommendation> ApplyTextSearch(
        IQueryable<Recommendation> query,
        string? search
    )
    {
        if (string.IsNullOrWhiteSpace(search))
            return query;

        var term = search.Trim().ToLowerInvariant();

        return query.Where(s =>
            _db.Set<EntityTranslation>()
                .Any(e =>
                    e.EntityType == CatalogEntityTypes.Recommendation
                    && e.EntityId == s.Id
                    && e.Field == NameField
                    && e.Locale == TranslatableRegistry.AdminLocale
                    && e.IsActive
                    && e.Value.ToLower().Contains(term)
                )
        );
    }

    protected override Dictionary<string, Expression<Func<Recommendation, object?>>> SortFields =>
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["name"] = s =>
                _db.Set<EntityTranslation>()
                    .Where(e =>
                        e.EntityType == CatalogEntityTypes.Recommendation
                        && e.EntityId == s.Id
                        && e.Field == NameField
                        && e.Locale == TranslatableRegistry.AdminLocale
                        && e.IsActive
                    )
                    .Select(e => e.Value)
                    .FirstOrDefault(),
            ["isActive"] = s => s.IsActive,
            ["createdAt"] = s => s.CreatedAt,
        };

    // createdAt y no name: ordenar por nombre cobra la subconsulta correlacionada en todo listado,
    // incluso cuando nadie pidió ese orden.
    protected override string DefaultSortField => "createdAt";
    protected override SortDirection DefaultSortDirection => SortDirection.Desc;

    public async Task<HashSet<Guid>> FindActiveIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct = default
    )
    {
        if (ids.Count == 0)
            return [];

        var distinct = ids.Distinct().ToList();

        var found = await Query()
            .AsNoTracking()
            .Where(r => distinct.Contains(r.Id) && r.IsActive)
            .Select(r => r.Id)
            .ToListAsync(ct);

        return found.ToHashSet();
    }
}
