using Setup.Domain.Exceptions;

namespace Catalog.Domain.Entities;

/// <summary>
/// Vínculo entre un tour y una recomendación. Sin datos propios: el vínculo es el dato.
///
/// Clave compuesta (TourId, RecommendationId): no hereda de BaseEntity, así que no tiene Id, ni
/// IsActive, ni timestamps. Es la misma forma que Auth.Domain.Entities.AccountRole.
/// El texto de la recomendación vive en i18n.entity_translations colgando de Recommendation.
/// </summary>
public sealed class TourRecommendation
{
    public Guid TourId { get; private set; }
    public Guid RecommendationId { get; private set; }

    private TourRecommendation() { }

    public TourRecommendation(Guid tourId, Guid recommendationId)
    {
        DomainException.ThrowIf(tourId == Guid.Empty, "El tour es obligatorio.");
        DomainException.ThrowIf(recommendationId == Guid.Empty, "La recomendación es obligatoria.");

        TourId = tourId;
        RecommendationId = recommendationId;
    }
}
