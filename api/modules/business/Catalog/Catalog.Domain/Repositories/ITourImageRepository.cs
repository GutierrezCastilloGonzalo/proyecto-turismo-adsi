using Catalog.Domain.Entities;
using Setup.Domain.Repositories;

namespace Catalog.Domain.Repositories;

public interface ITourImageRepository : IEntityRepository<TourImage>
{
    /// <summary>
    /// Las imágenes del tour ordenadas por (SortOrder, CreatedAt). Sin rastreo: es la lectura que
    /// consumen las consultas. SortOrder no es único, así que CreatedAt es el desempate que hace
    /// determinista el orden.
    /// </summary>
    Task<List<TourImage>> FindByTourAsync(Guid tourId, CancellationToken ct = default);

    /// <summary>
    /// Igual que <see cref="FindByTourAsync"/> pero <b>rastreada</b>: la usa el reordenamiento, que
    /// muta cada fila.
    /// </summary>
    Task<List<TourImage>> FindTrackedByTourAsync(Guid tourId, CancellationToken ct = default);

    /// <summary>Ids de las imágenes del tour. Existe para la limpieza i18n de DeleteTour.</summary>
    Task<List<Guid>> FindIdsByTourAsync(Guid tourId, CancellationToken ct = default);

    /// <summary>La portada actual del tour, rastreada para poder soltarla. Null si no hay.</summary>
    Task<TourImage?> GetCoverAsync(Guid tourId, CancellationToken ct = default);

    /// <summary>
    /// La imagen que hereda la portada cuando se borra la actual: la de menor (SortOrder, CreatedAt)
    /// excluyendo <paramref name="excludeId"/>. Rastreada. Null si el tour se queda sin imágenes.
    /// </summary>
    Task<TourImage?> FindNextCoverCandidateAsync(
        Guid tourId,
        Guid excludeId,
        CancellationToken ct = default
    );

    /// <summary>El mayor SortOrder del tour, o null si no tiene imágenes.</summary>
    Task<int?> GetMaxSortOrderAsync(Guid tourId, CancellationToken ct = default);

    /// <summary>Cuántas imágenes tiene el tour. Es la fuente del tope por tour.</summary>
    Task<int> CountByTourAsync(Guid tourId, CancellationToken ct = default);
}
