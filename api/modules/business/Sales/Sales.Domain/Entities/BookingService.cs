using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Sales.Domain.Entities;

/// <summary>
/// Servicio incluido o no incluido de la cotización/reserva. Es un SNAPSHOT copiado de
/// <c>catalog.tour_services</c> al agregar una línea de tour, o añadido manualmente por el asesor.
/// Editable mientras la reserva está en cotización; la plantilla del tour no se toca.
/// </summary>
public sealed class BookingService : AggregateRoot
{
    public const int ServiceNameMaxLength = 500;
    public const int NotesMaxLength = 1000;

    public Guid BookingId { get; private set; }
    public Booking Booking { get; private set; } = null!;

    /// <summary>Línea de tour que lo trajo; null si el asesor lo agregó a mano a nivel de paquete.</summary>
    public Guid? BookingItemId { get; private set; }
    public BookingItem? BookingItem { get; private set; }

    /// <summary>Vínculo opcional al servicio del catálogo.</summary>
    public Guid? ServiceId { get; private set; }

    /// <summary>Nombre del servicio congelado en el idioma de la cotización.</summary>
    public string ServiceName { get; private set; } = null!;

    /// <summary>True = Incluido, False = No incluido.</summary>
    public bool IsIncluded { get; private set; }

    /// <summary>Notas adicionales o aclaraciones (ej. "Solo incluye almuerzo vegetariano").</summary>
    public string? Notes { get; private set; }

    public int SortOrder { get; private set; }

    /// <summary>Indica si el texto, notas o inclusión difieren del origen.</summary>
    public bool IsEdited { get; private set; }

    private BookingService() { }

    public BookingService(
        Guid bookingId,
        Guid? bookingItemId,
        Guid? serviceId,
        string serviceName,
        bool isIncluded,
        int sortOrder,
        string? notes = null,
        bool isEdited = false
    )
    {
        DomainException.ThrowIf(bookingId == Guid.Empty, "La reserva es obligatoria.");
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(serviceName),
            "El nombre del servicio es obligatorio."
        );
        DomainException.ThrowIf(sortOrder < 0, "El orden no puede ser negativo.");

        BookingId = bookingId;
        BookingItemId = bookingItemId == Guid.Empty ? null : bookingItemId;
        ServiceId = serviceId == Guid.Empty ? null : serviceId;
        ServiceName = Truncate(serviceName.Trim(), ServiceNameMaxLength);
        IsIncluded = isIncluded;
        SortOrder = sortOrder;
        Notes = Normalize(notes, NotesMaxLength);
        IsEdited = isEdited;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public static BookingService ForTour(
        Guid bookingId,
        Guid bookingItemId,
        Guid? serviceId,
        string serviceName,
        bool isIncluded,
        int sortOrder
    ) =>
        new(
            bookingId,
            bookingItemId,
            serviceId,
            serviceName,
            isIncluded,
            sortOrder,
            isEdited: false
        );

    public static BookingService Manual(
        Guid bookingId,
        string serviceName,
        bool isIncluded,
        int sortOrder,
        string? notes = null,
        Guid? bookingItemId = null,
        Guid? serviceId = null
    ) =>
        new(
            bookingId,
            bookingItemId,
            serviceId,
            serviceName,
            isIncluded,
            sortOrder,
            notes,
            isEdited: true
        );

    public void Update(string serviceName, bool isIncluded, string? notes)
    {
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(serviceName),
            "El nombre del servicio es obligatorio."
        );
        ServiceName = Truncate(serviceName.Trim(), ServiceNameMaxLength);
        IsIncluded = isIncluded;
        Notes = Normalize(notes, NotesMaxLength);
        IsEdited = true;
        TouchUpdatedAt();
    }

    public void SetSortOrder(int sortOrder)
    {
        DomainException.ThrowIf(sortOrder < 0, "El orden no puede ser negativo.");
        if (SortOrder == sortOrder)
            return;
        SortOrder = sortOrder;
        TouchUpdatedAt();
    }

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

    private static string Truncate(string value, int max) =>
        value.Length <= max ? value : value[..max];

    private static string? Normalize(string? value, int maxLen) =>
        string.IsNullOrWhiteSpace(value) ? null : Truncate(value.Trim(), maxLen);
}
