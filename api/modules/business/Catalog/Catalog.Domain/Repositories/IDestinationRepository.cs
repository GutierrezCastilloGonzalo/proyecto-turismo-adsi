using Catalog.Domain.Entities;
using Setup.Domain.Repositories;

namespace Catalog.Domain.Repositories;

public interface IDestinationRepository : IEntityRepository<Destination>
{
    /// <summary>
    /// De los ids pedidos, cuáles existen y están activos. Una query para todo el lote, no una por
    /// id: lo usa el reemplazo de los destinos de un tour para validar la lista entera.
    /// </summary>
    Task<HashSet<Guid>> FindActiveIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct = default
    );
}
