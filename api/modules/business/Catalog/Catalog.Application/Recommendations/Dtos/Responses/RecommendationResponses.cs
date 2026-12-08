namespace Catalog.Application.Recommendations.Dtos;

/// <summary>
/// Name es nullable a propósito: se resuelve contra i18n.entity_translations en AdminLocale ('es').
/// Un null significa que la recomendación no tiene esa fila —dato cargado por fuera de la aplicación—,
/// y esa señal se pierde si se colapsa a cadena vacía.
/// </summary>
public sealed record RecommendationResponse(
    Guid Id,
    string? Name,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    DateTimeOffset? DeletedAt
);

public sealed record MessageResponse(string Message);
