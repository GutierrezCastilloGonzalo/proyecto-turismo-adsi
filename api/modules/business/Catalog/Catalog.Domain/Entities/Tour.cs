using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Catalog.Domain.Entities;

/// <summary>
/// Paquete turístico. Tabla puramente estructural: el nombre y la descripción NO son columnas,
/// viven en i18n.entity_translations (entity_type = 'Tour'), en todos los idiomas incluido el
/// español. Por eso Update no recibe texto: lo escribe el handler vía IEntityTranslationSync.
/// </summary>
public sealed class Tour : AggregateRoot
{
    public int Days { get; private set; }
    public int Nights { get; private set; }

    private Tour() { }

    public Tour(int days, int nights)
    {
        Validate(days, nights);

        Days = days;
        Nights = nights;
        IsActive = true;
        // Obligatorio: ningún interceptor sella CreatedAt (UpdatedAtStampInterceptor sólo toca
        // UpdatedAt en Modified). Sin esta línea queda en 0001-01-01 → -infinity en Postgres, y
        // rompe el orden por defecto del repositorio y los filtros DateFrom/DateTo.
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void Update(int days, int nights)
    {
        Validate(days, nights);

        Days = days;
        Nights = nights;
        TouchUpdatedAt();
    }

    public void Deactivate() => SoftDelete();

    public void Activate() => Restore();

    private static void Validate(int days, int nights)
    {
        DomainException.ThrowIf(days <= 0, "Los días deben ser mayores a cero.");
        DomainException.ThrowIf(nights < 0, "Las noches no pueden ser negativas.");
    }
}
