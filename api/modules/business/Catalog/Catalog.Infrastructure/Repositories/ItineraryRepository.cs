using Catalog.Domain.Entities;
using Catalog.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Setup.Infrastructure.Repositories;

namespace Catalog.Infrastructure.Repositories;

/// <summary>
/// Sin ApplyTextSearch ni SortFields: el listado no pagina ni busca, devuelve los días del tour
/// enteros y ordenados por número. Buscar por título obligaría a la subconsulta correlacionada
/// contra i18n que usa TourRepository, y son quince filas que siempre se piden juntas.
/// </summary>
public sealed class ItineraryRepository(DbContext context)
    : EntityRepository<Itinerary>(context),
        IItineraryRepository
{
    // Devuelve todas las filas, activas o no, a propósito: hoy nada llama SoftDelete() sobre un
    // itinerario (DeleteItinerary hace Remove físico), así que no hay estado archivado que
    // filtrar. Si algún día se expone archivar un día, este método necesita el filtro explícito
    // (igual que Tour/Service/Recommendation vía BuildBaseQuery), porque Query() por sí solo no
    // lo aplica.
    public Task<List<Itinerary>> FindByTourAsync(Guid tourId, CancellationToken ct = default) =>
        Query()
            .AsNoTracking()
            .Where(x => x.TourId == tourId)
            .OrderBy(x => x.DayNumber)
            .ToListAsync(ct);

    public Task<bool> ExistsDayAsync(
        Guid tourId,
        int dayNumber,
        Guid? excludeId = null,
        CancellationToken ct = default
    )
    {
        var query = Query().Where(x => x.TourId == tourId && x.DayNumber == dayNumber);

        if (excludeId.HasValue)
            query = query.Where(x => x.Id != excludeId.Value);

        return query.AnyAsync(ct);
    }

    public Task<List<Guid>> FindIdsByTourAsync(Guid tourId, CancellationToken ct = default) =>
        Query().AsNoTracking().Where(x => x.TourId == tourId).Select(x => x.Id).ToListAsync(ct);
}
