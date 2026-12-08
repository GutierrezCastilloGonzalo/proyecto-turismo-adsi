using Catalog.Domain.Entities;
using Setup.Domain.Repositories;

namespace Catalog.Domain.Repositories;

public interface IItineraryRepository : IEntityRepository<Itinerary>
{
    /// <summary>Los días del tour ordenados por DayNumber ascendente. Es el único orden que existe.</summary>
    Task<List<Itinerary>> FindByTourAsync(Guid tourId, CancellationToken ct = default);

    /// <summary>
    /// ¿El tour ya tiene ese día? <paramref name="excludeId"/> deja fuera al propio itinerario en
    /// Update, para que guardar sin cambiar el número no choque consigo mismo.
    /// </summary>
    Task<bool> ExistsDayAsync(
        Guid tourId,
        int dayNumber,
        Guid? excludeId = null,
        CancellationToken ct = default
    );

    /// <summary>Ids de los días del tour. Existe para la limpieza i18n de DeleteTour.</summary>
    Task<List<Guid>> FindIdsByTourAsync(Guid tourId, CancellationToken ct = default);
}
