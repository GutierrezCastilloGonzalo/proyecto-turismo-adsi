using Setup.Domain.Exceptions;

namespace Catalog.Domain.Entities;

/// <summary>
/// Vínculo entre un tour y un tag. Sin datos propios: el vínculo es el dato.
///
/// Clave compuesta (TourId, TagId): no hereda de BaseEntity, así que no tiene Id, ni
/// IsActive, ni timestamps. Es la misma forma que Auth.Domain.Entities.AccountRole.
/// El texto del tag vive en i18n.entity_translations colgando de Tag.
/// </summary>
public sealed class TourTagLink
{
    public Guid TourId { get; private set; }
    public Guid TagId { get; private set; }

    private TourTagLink() { }

    public TourTagLink(Guid tourId, Guid tagId)
    {
        DomainException.ThrowIf(tourId == Guid.Empty, "El tour es obligatorio.");
        DomainException.ThrowIf(tagId == Guid.Empty, "El tag es obligatorio.");

        TourId = tourId;
        TagId = tagId;
    }
}
