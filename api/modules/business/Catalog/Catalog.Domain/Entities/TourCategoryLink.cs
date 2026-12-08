using Setup.Domain.Exceptions;

namespace Catalog.Domain.Entities;

/// <summary>
/// Vínculo entre un tour y una categoría. Sin datos propios: el vínculo es el dato.
///
/// Clave compuesta (TourId, TourCategoryId): no hereda de BaseEntity, así que no tiene Id, ni
/// IsActive, ni timestamps. Es la misma forma que Auth.Domain.Entities.AccountRole.
/// El texto de la categoría vive en i18n.entity_translations colgando de TourCategory.
/// </summary>
public sealed class TourCategoryLink
{
    public Guid TourId { get; private set; }
    public Guid TourCategoryId { get; private set; }

    private TourCategoryLink() { }

    public TourCategoryLink(Guid tourId, Guid tourCategoryId)
    {
        DomainException.ThrowIf(tourId == Guid.Empty, "El tour es obligatorio.");
        DomainException.ThrowIf(tourCategoryId == Guid.Empty, "La categoría es obligatoria.");

        TourId = tourId;
        TourCategoryId = tourCategoryId;
    }
}
