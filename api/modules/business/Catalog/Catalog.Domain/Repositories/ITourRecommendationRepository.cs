using Catalog.Domain.Entities;
using Setup.Domain.Repositories;

namespace Catalog.Domain.Repositories;

/// <summary>
/// Hereda IRepository y no IEntityRepository: esa última exige where T : BaseEntity y trae
/// FindByIdAsync, paginación y filtros de fecha que no significan nada sobre una clave compuesta.
/// </summary>
public interface ITourRecommendationRepository : IRepository<TourRecommendation>
{
    Task<List<TourRecommendation>> FindByTourAsync(Guid tourId, CancellationToken ct = default);

    /// <summary>
    /// Deja el tour con exactamente estos vínculos. Diferencial, no borrar-y-recrear, por la misma
    /// razón que en ITourServiceRepository. No hace flush.
    /// </summary>
    Task ReplaceForTourAsync(
        Guid tourId,
        IReadOnlyCollection<TourRecommendation> links,
        CancellationToken ct = default
    );
}
