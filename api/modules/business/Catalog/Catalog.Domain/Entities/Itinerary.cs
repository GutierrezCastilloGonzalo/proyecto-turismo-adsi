using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Catalog.Domain.Entities;

/// <summary>
/// Un día de un tour (Día 1, Día 2…). Tabla puramente estructural: el título y el relato NO son
/// columnas, viven en i18n.entity_translations (entity_type = 'Itinerary'), en todos los idiomas
/// incluido el español. Por eso Update no recibe texto: lo escribe el handler vía
/// IEntityTranslationSync.
/// </summary>
public sealed class Itinerary : AggregateRoot
{
    public Guid TourId { get; private set; }
    public Tour Tour { get; private set; } = null!;
    public int DayNumber { get; private set; }

    private Itinerary() { }

    public Itinerary(Guid tourId, int dayNumber)
    {
        DomainException.ThrowIf(tourId == Guid.Empty, "El tour es obligatorio.");
        Validate(dayNumber);

        TourId = tourId;
        DayNumber = dayNumber;
        IsActive = true;
        // Obligatorio: ningún interceptor sella CreatedAt (UpdatedAtStampInterceptor sólo toca
        // UpdatedAt en Modified). Sin esta línea queda en 0001-01-01 → -infinity en Postgres.
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void Update(int dayNumber)
    {
        Validate(dayNumber);

        DayNumber = dayNumber;
        TouchUpdatedAt();
    }

    private static void Validate(int dayNumber) =>
        DomainException.ThrowIf(dayNumber <= 0, "El número de día debe ser mayor a cero.");
}
