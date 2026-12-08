using Catalog.Domain.Entities;
using Setup.Domain.Repositories;

namespace Catalog.Domain.Repositories;

/// <summary>
/// Hereda IRepository y no IEntityRepository: esa última exige where T : BaseEntity y trae
/// FindByIdAsync, paginación y filtros de fecha que no significan nada sobre una clave compuesta.
/// </summary>
public interface ITourServiceRepository : IRepository<TourService>
{
    Task<List<TourService>> FindByTourAsync(Guid tourId, CancellationToken ct = default);

    /// <summary>
    /// Deja el tour con exactamente estos vínculos. Diferencial, no borrar-y-recrear: el vínculo
    /// que se conserva sólo tiene su flag ajustado, en vez de un DELETE + INSERT innecesario.
    /// No hace flush: el SaveChanges lo hace CommandHandler dentro de su transacción.
    /// </summary>
    Task ReplaceForTourAsync(
        Guid tourId,
        IReadOnlyCollection<TourService> links,
        CancellationToken ct = default
    );
}
