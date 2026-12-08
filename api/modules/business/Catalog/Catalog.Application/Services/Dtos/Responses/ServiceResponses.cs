namespace Catalog.Application.Services.Dtos;

/// <summary>
/// Name es nullable a propósito: se resuelve contra i18n.entity_translations en AdminLocale ('es').
/// Un null significa que el servicio no tiene esa fila —dato cargado por fuera de la aplicación—,
/// y esa señal se pierde si se colapsa a cadena vacía.
/// </summary>
public sealed record ServiceResponse(
    Guid Id,
    string? Name,
    string ServiceType,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    DateTimeOffset? DeletedAt
);

public sealed record MessageResponse(string Message);
