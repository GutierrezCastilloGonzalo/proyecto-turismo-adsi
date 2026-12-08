using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Sales.Domain.Entities;

/// <summary>
/// Recomendación de la cotización/reserva. Es un SNAPSHOT copiado de
/// <c>catalog.tour_recommendations</c> al agregar una línea de tour, o añadido manualmente por el asesor.
/// Editable mientras la reserva está en cotización; la plantilla del tour no se toca.
/// </summary>
public sealed class BookingRecommendation : AggregateRoot
{
    public const int RecommendationTextMaxLength = 2000;

    public Guid BookingId { get; private set; }
    public Booking Booking { get; private set; } = null!;

    /// <summary>Línea de tour que lo trajo; null si el asesor lo agregó a mano a nivel de paquete.</summary>
    public Guid? BookingItemId { get; private set; }
    public BookingItem? BookingItem { get; private set; }

    /// <summary>Vínculo opcional a la recomendación del catálogo.</summary>
    public Guid? RecommendationId { get; private set; }

    /// <summary>Texto de la recomendación congelado en el idioma de la cotización.</summary>
    public string RecommendationText { get; private set; } = null!;

    public int SortOrder { get; private set; }

    /// <summary>Indica si el texto difiere del origen.</summary>
    public bool IsEdited { get; private set; }

    private BookingRecommendation() { }

    public BookingRecommendation(
        Guid bookingId,
        Guid? bookingItemId,
        Guid? recommendationId,
        string recommendationText,
        int sortOrder,
        bool isEdited = false
    )
    {
        DomainException.ThrowIf(bookingId == Guid.Empty, "La reserva es obligatoria.");
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(recommendationText),
            "El texto de la recomendación es obligatorio."
        );
        DomainException.ThrowIf(sortOrder < 0, "El orden no puede ser negativo.");

        BookingId = bookingId;
        BookingItemId = bookingItemId == Guid.Empty ? null : bookingItemId;
        RecommendationId = recommendationId == Guid.Empty ? null : recommendationId;
        RecommendationText = Truncate(recommendationText.Trim(), RecommendationTextMaxLength);
        SortOrder = sortOrder;
        IsEdited = isEdited;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public static BookingRecommendation ForTour(
        Guid bookingId,
        Guid bookingItemId,
        Guid? recommendationId,
        string recommendationText,
        int sortOrder
    ) =>
        new(
            bookingId,
            bookingItemId,
            recommendationId,
            recommendationText,
            sortOrder,
            isEdited: false
        );

    public static BookingRecommendation Manual(
        Guid bookingId,
        string recommendationText,
        int sortOrder,
        Guid? bookingItemId = null,
        Guid? recommendationId = null
    ) =>
        new(
            bookingId,
            bookingItemId,
            recommendationId,
            recommendationText,
            sortOrder,
            isEdited: true
        );

    public void Update(string recommendationText)
    {
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(recommendationText),
            "El texto de la recomendación es obligatorio."
        );
        RecommendationText = Truncate(recommendationText.Trim(), RecommendationTextMaxLength);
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
}
