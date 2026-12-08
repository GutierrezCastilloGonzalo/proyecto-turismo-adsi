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
/// Tour no tiene columna de nombre, así que buscar y ordenar por nombre resuelven contra
/// i18n.entity_translations. Ambas filtran por AdminLocale y no por todos los locales: el listado
/// muestra 'es', y matchear el nombre en inglés se vería como un falso positivo en la grilla.
/// </summary>
public sealed class TourRepository(DbContext context)
    : EntityRepository<Tour>(context),
        ITourRepository
{
    private const string NameField = "name";

    // Campo propio y no el parámetro del constructor primario: usarlo directo en los miembros
    // dispara CS9107 (se captura y además se pasa al ctor base), y el CI corre con
    // TreatWarningsAsErrors.
    private readonly DbContext _db = context;

    /// <summary>
    /// EXISTS correlacionado. Va acá y no en SearchProperties porque ApplySearch arma
    /// "prop != null && prop.ToLower().Contains(term)", lo que emitiría la subconsulta dos veces.
    /// </summary>
    protected override IQueryable<Tour> ApplyTextSearch(IQueryable<Tour> query, string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
            return query;

        var term = search.Trim().ToLowerInvariant();

        return query.Where(t =>
            _db.Set<EntityTranslation>()
                .Any(e =>
                    e.EntityType == CatalogEntityTypes.Tour
                    && e.EntityId == t.Id
                    && e.Field == NameField
                    && e.Locale == TranslatableRegistry.AdminLocale
                    && e.IsActive
                    && e.Value.ToLower().Contains(term)
                )
        );
    }

    protected override Dictionary<string, Expression<Func<Tour, object?>>> SortFields =>
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["name"] = t =>
                _db.Set<EntityTranslation>()
                    .Where(e =>
                        e.EntityType == CatalogEntityTypes.Tour
                        && e.EntityId == t.Id
                        && e.Field == NameField
                        && e.Locale == TranslatableRegistry.AdminLocale
                        && e.IsActive
                    )
                    .Select(e => e.Value)
                    .FirstOrDefault(),
            ["days"] = t => t.Days,
            ["nights"] = t => t.Nights,
            ["isActive"] = t => t.IsActive,
            ["createdAt"] = t => t.CreatedAt,
        };

    // createdAt y no name: ordenar por nombre cobra la subconsulta correlacionada en todo listado,
    // incluso cuando nadie pidió ese orden.
    protected override string DefaultSortField => "createdAt";
    protected override SortDirection DefaultSortDirection => SortDirection.Desc;
}
