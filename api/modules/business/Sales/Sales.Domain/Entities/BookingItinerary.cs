using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Sales.Domain.Entities;

/// <summary>
/// Un día del itinerario del paquete. Es una FOTO del día de plantilla del tour
/// (<see cref="SourceItineraryId"/>) copiada al agregar la línea, en el idioma de la cotización
/// y en una sola lengua — no pasa por i18n. Editable mientras la reserva es cotización; la
/// plantilla del tour no se toca. Los días van numerados seguidos 1..N en toda la reserva, sin
/// importar de qué tour vengan: el asesor decide el orden del viaje.
/// </summary>
public sealed class BookingItinerary : AggregateRoot
{
    public const int TitleMaxLength = 2000;
    public const int DescriptionMaxLength = 10000;

    public Guid BookingId { get; private set; }
    public Booking Booking { get; private set; } = null!;

    /// <summary>Línea de tour que lo trajo; null si el asesor lo agregó a mano.</summary>
    public Guid? BookingItemId { get; private set; }
    public BookingItem? BookingItem { get; private set; }

    public int DayNumber { get; private set; }
    public string Title { get; private set; } = null!;

    /// <summary>HTML saneado (mismo formato que el relato de la plantilla).</summary>
    public string? Description { get; private set; }

    /// <summary>De qué día de plantilla salió; sin FK, sólo trazabilidad.</summary>
    public Guid? SourceItineraryId { get; private set; }

    /// <summary>
    /// Título, relato o costos difieren de la plantilla. Al quitar la línea el admin avisa que
    /// se pierden; "volver a la plantilla" lo limpia.
    /// </summary>
    public bool IsEdited { get; private set; }

    private BookingItinerary() { }

    public BookingItinerary(
        Guid bookingId,
        Guid? bookingItemId,
        int dayNumber,
        string title,
        string? description,
        Guid? sourceItineraryId = null
    )
    {
        DomainException.ThrowIf(bookingId == Guid.Empty, "La reserva es obligatoria.");
        DomainException.ThrowIf(
            bookingItemId == Guid.Empty,
            "La línea del paquete no puede ser un id vacío."
        );
        ValidateDay(dayNumber);
        ValidateText(title, description);

        BookingId = bookingId;
        BookingItemId = bookingItemId;
        DayNumber = dayNumber;
        Title = title.Trim();
        Description = Normalize(description);
        SourceItineraryId = sourceItineraryId == Guid.Empty ? null : sourceItineraryId;
        IsEdited = false;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void Update(string title, string? description)
    {
        ValidateText(title, description);
        Title = title.Trim();
        Description = Normalize(description);
        IsEdited = true;
        TouchUpdatedAt();
    }

    /// <summary>Lo llaman los costos del día cuando cambian: el día ya no es la plantilla.</summary>
    public void MarkEdited()
    {
        if (IsEdited)
            return;
        IsEdited = true;
        TouchUpdatedAt();
    }

    /// <summary>Renumeración: no cuenta como edición del contenido.</summary>
    public void SetDayNumber(int dayNumber)
    {
        ValidateDay(dayNumber);
        if (DayNumber == dayNumber)
            return;
        DayNumber = dayNumber;
        TouchUpdatedAt();
    }

    /// <summary>Reasigna el día a otra línea hermana del mismo tour al eliminar una variante.</summary>
    public void ReassignBookingItem(Guid bookingItemId)
    {
        DomainException.ThrowIf(
            bookingItemId == Guid.Empty,
            "La línea del paquete es obligatoria."
        );
        if (BookingItemId == bookingItemId)
            return;
        BookingItemId = bookingItemId;
        TouchUpdatedAt();
    }

    private static void ValidateDay(int dayNumber) =>
        DomainException.ThrowIf(dayNumber <= 0, "El número de día debe ser mayor a cero.");

    private static void ValidateText(string title, string? description)
    {
        DomainException.ThrowIf(string.IsNullOrWhiteSpace(title), "El título es obligatorio.");
        DomainException.ThrowIf(
            title.Trim().Length > TitleMaxLength,
            $"El título no puede superar {TitleMaxLength} caracteres."
        );
        DomainException.ThrowIf(
            (description?.Trim().Length ?? 0) > DescriptionMaxLength,
            $"El relato no puede superar {DescriptionMaxLength} caracteres."
        );
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
