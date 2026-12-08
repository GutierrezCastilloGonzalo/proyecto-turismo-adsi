namespace Catalog.Application.TourRecommendations.Dtos;

/// <summary>
/// Name es nullable a propósito: se resuelve contra i18n.entity_translations en AdminLocale ('es').
/// Un null significa que la recomendación no tiene esa fila, y esa señal se pierde si se colapsa a
/// cadena vacía.
/// </summary>
public sealed record TourRecommendationResponse(Guid RecommendationId, string? Name);

public sealed record MessageResponse(string Message);
