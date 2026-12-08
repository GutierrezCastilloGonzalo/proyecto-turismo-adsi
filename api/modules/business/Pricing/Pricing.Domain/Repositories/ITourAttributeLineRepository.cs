using Pricing.Domain.Entities;
using Setup.Domain.Repositories;

namespace Pricing.Domain.Repositories;

public interface ITourAttributeLineRepository : IEntityRepository<TourAttributeLine>
{
    /// <summary>Ejes por los que varía el tour, con el atributo cargado. Ordenadas por SortOrder.</summary>
    Task<IReadOnlyList<TourAttributeLine>> ListByTourAsync(
        Guid tourId,
        CancellationToken ct = default
    );

    Task<TourAttributeLine?> FindByTourAndAttributeAsync(
        Guid tourId,
        Guid variantAttributeId,
        CancellationToken ct = default
    );
}
