namespace Catalog.Application.TourDestinations.Dtos;

/// <summary>
/// Name es nullable a propósito: se resuelve contra i18n.entity_translations en AdminLocale ('es').
/// Un null significa que el destino no tiene esa fila, y esa señal se pierde si se colapsa a
/// cadena vacía.
/// </summary>
public sealed record TourDestinationResponse(Guid DestinationId, string? Name);

public sealed record MessageResponse(string Message);
