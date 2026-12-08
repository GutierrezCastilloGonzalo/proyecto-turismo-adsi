using Catalog.Domain.Entities;
using Setup.Domain.Repositories;

namespace Catalog.Domain.Repositories;

public interface ITourCategoryRepository : IEntityRepository<TourCategory>
{
    /// <summary>
    /// De los ids pedidos, cuáles existen y están activos. Una query para todo el lote, no una por
    /// id: lo usa el reemplazo de las categorías de un tour para validar la lista entera.
    /// </summary>
    Task<HashSet<Guid>> FindActiveIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct = default
    );
}
