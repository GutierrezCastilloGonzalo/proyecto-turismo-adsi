namespace Catalog.Application.TourImages.Dtos;

/// <summary>
/// El StoredFile se aplana en Url/FileName/ContentType/Size/UploadedAt: el cliente no necesita
/// conocer la forma del jsonb, y aplanarlo deja el contrato estable si el VO cambia.
/// <para>
/// AltText es nullable a propósito: se resuelve contra i18n.entity_translations en AdminLocale
/// ('es'). Un null significa que la imagen no tiene esa fila —imagen sin alt, o cargada por fuera de
/// la aplicación—, y esa señal se pierde si se colapsa a cadena vacía.
/// </para>
/// </summary>
public sealed record TourImageResponse(
    Guid Id,
    Guid TourId,
    string Url,
    string FileName,
    string? ContentType,
    long? Size,
    DateTimeOffset? UploadedAt,
    string? AltText,
    bool IsCover,
    int SortOrder,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    DateTimeOffset? DeletedAt,
    Guid? ItineraryId = null,
    List<Guid>? ItineraryIds = null
);

public sealed record MessageResponse(string Message);
