using Catalog.Domain.Entities;
using Catalog.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Setup.Infrastructure.Repositories;

namespace Catalog.Infrastructure.Repositories;

/// <summary>
/// Sin ApplyTextSearch ni SortFields: la galería no pagina ni busca, devuelve las imágenes del tour
/// enteras y ordenadas. Buscar por alt obligaría a la subconsulta correlacionada contra i18n que usa
/// TourRepository, y son pocas filas que siempre se piden juntas.
/// <para>
/// Query() no aplica ningún filtro global, así que estos métodos devuelven filas archivadas igual.
/// Hoy nada llama SoftDelete() sobre una imagen (DeleteTourImage hace Remove físico); si algún día
/// se expone archivar una imagen, cada método necesita el filtro explícito por IsActive.
/// </para>
/// </summary>
public sealed class TourImageRepository(DbContext context)
    : EntityRepository<TourImage>(context),
        ITourImageRepository
{
    public Task<List<TourImage>> FindByTourAsync(Guid tourId, CancellationToken ct = default) =>
        OrderedByTour(tourId).Include(x => x.Itineraries).AsNoTracking().ToListAsync(ct);

    public Task<List<TourImage>> FindTrackedByTourAsync(
        Guid tourId,
        CancellationToken ct = default
    ) => OrderedByTour(tourId).Include(x => x.Itineraries).ToListAsync(ct);

    public override Task<TourImage?> FindByIdUnfilteredAsync(
        Guid id,
        CancellationToken ct = default
    ) => Query().Include(x => x.Itineraries).FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<List<Guid>> FindIdsByTourAsync(Guid tourId, CancellationToken ct = default) =>
        Query().AsNoTracking().Where(x => x.TourId == tourId).Select(x => x.Id).ToListAsync(ct);

    // Rastreada a propósito: quien pide la portada actual es el swap, que necesita soltarla.
    public Task<TourImage?> GetCoverAsync(Guid tourId, CancellationToken ct = default) =>
        Query().FirstOrDefaultAsync(x => x.TourId == tourId && x.IsCover, ct);

    public Task<TourImage?> FindNextCoverCandidateAsync(
        Guid tourId,
        Guid excludeId,
        CancellationToken ct = default
    ) => OrderedByTour(tourId).Where(x => x.Id != excludeId).FirstOrDefaultAsync(ct);

    public async Task<int?> GetMaxSortOrderAsync(Guid tourId, CancellationToken ct = default)
    {
        // Max() sobre int lanza si la secuencia está vacía; la proyección a int? devuelve null.
        var max = await Query()
            .AsNoTracking()
            .Where(x => x.TourId == tourId)
            .Select(x => (int?)x.SortOrder)
            .MaxAsync(ct);

        return max;
    }

    public Task<int> CountByTourAsync(Guid tourId, CancellationToken ct = default) =>
        Query().AsNoTracking().CountAsync(x => x.TourId == tourId, ct);

    // SortOrder no es único: CreatedAt es el desempate que hace determinista el orden.
    private IQueryable<TourImage> OrderedByTour(Guid tourId) =>
        Query().Where(x => x.TourId == tourId).OrderBy(x => x.SortOrder).ThenBy(x => x.CreatedAt);
}
