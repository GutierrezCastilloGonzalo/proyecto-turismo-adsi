using Setup.Domain.Repositories;
using Suppliers.Domain.Entities;

namespace Suppliers.Domain.Repositories;

public interface IItineraryCostRepository : IEntityRepository<ItineraryCost>
{
    Task<IReadOnlyList<ItineraryCost>> ListByItineraryIdAsync(
        Guid itineraryId,
        CancellationToken ct = default
    );

    /// <summary>
    /// Todos los costos activos de varios itinerarios a la vez (un tour entero). Usado por el
    /// cálculo de precio base sugerido — evita N+1 contra <see cref="ListByItineraryIdAsync"/>.
    /// </summary>
    Task<IReadOnlyList<ItineraryCost>> ListByItineraryIdsAsync(
        IReadOnlyCollection<Guid> itineraryIds,
        CancellationToken ct = default
    );
}
