namespace Catalog.Application.Tours.Dtos;

/// <summary>
/// Name y Description son nullable a propósito: se resuelven contra i18n.entity_translations en
/// AdminLocale ('es'). Un null significa que el tour no tiene esa fila —dato cargado por fuera de
/// la aplicación—, y esa señal se pierde si se colapsa a cadena vacía.
/// </summary>
public sealed record TourResponse(
    Guid Id,
    string? Name,
    string? Description,
    int Days,
    int Nights,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    DateTimeOffset? DeletedAt
);

public sealed record MessageResponse(string Message);
