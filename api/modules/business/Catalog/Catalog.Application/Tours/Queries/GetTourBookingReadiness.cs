using Catalog.Application.Itineraries.Queries;
using Catalog.Application.TourImages.Queries;
using Catalog.Application.TourRecommendations.Queries;
using Catalog.Application.TourServices.Queries;
using MediatR;

namespace Catalog.Application.Tours.Queries;

/// <summary>
/// Resumen para la hoja de ruta del admin (qué falta para que el tour sea vendible): conteos y
/// nombres, no las listas completas de itinerarios/imágenes/servicios/recomendaciones — esas
/// siguen viviendo en sus propios endpoints, que cada pestaña pide por su cuenta al abrirse.
/// </summary>
public sealed record TourBookingReadinessResponse(
    IReadOnlyList<int> ItineraryDayNumbers,
    int PhotoCount,
    bool HasCoverPhoto,
    IReadOnlyList<string> IncludedServiceNames,
    int IncludedServiceCount,
    int ExcludedServiceCount,
    IReadOnlyList<string> RecommendationNames,
    int RecommendationCount
);

public sealed record GetTourBookingReadinessQuery(Guid TourId)
    : IRequest<TourBookingReadinessResponse>;

/// <summary>
/// Reusa las queries de cada colección vía <see cref="ISender"/> en vez de repetir acceso a
/// datos: un solo request HTTP hacia el admin, pero la misma composición de nombres i18n que ya
/// hace cada query (sin duplicar lógica de traducción acá).
/// </summary>
public sealed class GetTourBookingReadinessQueryHandler(ISender sender)
    : IRequestHandler<GetTourBookingReadinessQuery, TourBookingReadinessResponse>
{
    public async Task<TourBookingReadinessResponse> Handle(
        GetTourBookingReadinessQuery request,
        CancellationToken ct
    )
    {
        var itineraries = await sender.Send(new GetItinerariesByTourQuery(request.TourId), ct);
        var images = await sender.Send(new GetTourImagesByTourQuery(request.TourId), ct);
        var services = await sender.Send(new GetTourServicesQuery(request.TourId), ct);
        var recommendations = await sender.Send(
            new GetTourRecommendationsQuery(request.TourId),
            ct
        );

        var included = services.Where(x => x.IsIncluded).ToList();
        var excluded = services.Where(x => !x.IsIncluded).ToList();

        return new TourBookingReadinessResponse(
            [.. itineraries.Select(x => x.DayNumber)],
            images.Count,
            images.Any(x => x.IsCover),
            [.. included.Select(x => x.Name ?? "—")],
            included.Count,
            excluded.Count,
            [.. recommendations.Select(x => x.Name ?? "—")],
            recommendations.Count
        );
    }
}
