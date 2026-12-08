namespace Catalog.Application.Itineraries.Dtos;

/// <summary>
/// Modelo estructurado para la generación de la Guía Turística en PDF.
/// Totalmente desacoplado de tarifas, divisas y costos de proveedores.
/// </summary>
public sealed record TourGuideDocumentModel(
    Guid TourId,
    string TourTitle,
    string? TourOverview,
    int TotalDays,
    int TotalNights,
    string EffectiveLocale,
    IReadOnlyList<TourGuideDayModel> Days,
    IReadOnlyList<TourGuideImageModel>? Images = null,
    IReadOnlyList<string>? IncludedServices = null,
    IReadOnlyList<string>? NotIncludedServices = null,
    IReadOnlyList<string>? Recommendations = null
);

public sealed record TourGuideDayModel(
    int DayNumber,
    string Title,
    string Description,
    IReadOnlyList<TourGuideImageModel>? Images = null
);

public sealed record TourGuideImageModel(
    string? AltText,
    string? Url,
    byte[]? ImageBytes = null,
    Guid? ItineraryId = null,
    IReadOnlyList<Guid>? ItineraryIds = null
);
