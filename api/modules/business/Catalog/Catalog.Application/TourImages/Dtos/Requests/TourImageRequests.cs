namespace Catalog.Application.TourImages.Dtos;

/// <summary>
/// El archivo NO viaja acá: llega como IFormFile por multipart y el controller lo convierte a
/// StorageFileDto. Este record es sólo la parte de texto del formulario.
/// </summary>
public sealed record UploadTourImageRequest(string? AltText, Guid? ItineraryId = null);

public sealed record UpdateTourImageAltTextRequest(string? AltText);

public sealed record AssignTourImageItineraryRequest(
    Guid? ItineraryId,
    List<Guid>? ItineraryIds = null
);

/// <summary>
/// ImageIds es nullable porque un body {} llega como null y MVC lo convierte en 400 antes de que
/// corra el validador; el controller mapea con `?? []` para que la regla del validador sea la que
/// hable. Es la lección del commit 1dc8154.
/// </summary>
public sealed record ReorderTourImagesRequest(List<Guid>? ImageIds);
