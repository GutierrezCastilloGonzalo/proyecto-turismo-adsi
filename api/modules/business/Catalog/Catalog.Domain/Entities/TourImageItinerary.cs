using Setup.Domain.Exceptions;

namespace Catalog.Domain.Entities;

/// <summary>
/// Vínculo muchos a muchos entre una foto de la galería del tour y un día de itinerario.
/// Permite que una misma imagen sea asignada a múltiples días (por ejemplo, Día 1 y Día 2).
/// </summary>
public sealed class TourImageItinerary
{
    public Guid TourImageId { get; private set; }
    public TourImage TourImage { get; private set; } = null!;

    public Guid ItineraryId { get; private set; }
    public Itinerary Itinerary { get; private set; } = null!;

    private TourImageItinerary() { }

    public TourImageItinerary(Guid tourImageId, Guid itineraryId)
    {
        DomainException.ThrowIf(tourImageId == Guid.Empty, "La imagen del tour es obligatoria.");
        DomainException.ThrowIf(itineraryId == Guid.Empty, "El día de itinerario es obligatorio.");

        TourImageId = tourImageId;
        ItineraryId = itineraryId;
    }
}
