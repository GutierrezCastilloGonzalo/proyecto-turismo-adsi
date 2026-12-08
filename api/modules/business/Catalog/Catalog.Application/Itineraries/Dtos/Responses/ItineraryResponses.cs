namespace Catalog.Application.Itineraries.Dtos;

/// <summary>
/// Title y Description son nullable a propósito: se resuelven contra i18n.entity_translations en
/// AdminLocale ('es'). Un null significa que el día no tiene esa fila —dato cargado por fuera de
/// la aplicación—, y esa señal se pierde si se colapsa a cadena vacía.
/// </summary>
public sealed record ItineraryResponse(
    Guid Id,
    Guid TourId,
    int DayNumber,
    string? Title,
    string? Description,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    DateTimeOffset? DeletedAt
);

public sealed record MessageResponse(string Message);
