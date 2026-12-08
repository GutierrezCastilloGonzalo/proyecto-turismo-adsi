using Setup.Domain.Exceptions;

namespace Catalog.Domain.Entities;

/// <summary>
/// Vínculo entre un tour y un destino. Sin datos propios: el vínculo es el dato.
///
/// Clave compuesta (TourId, DestinationId): no hereda de BaseEntity, así que no tiene Id, ni
/// IsActive, ni timestamps. Es la misma forma que Auth.Domain.Entities.AccountRole.
/// El texto del destino vive en i18n.entity_translations colgando de Destination.
/// </summary>
public sealed class TourDestinationLink
{
    public Guid TourId { get; private set; }
    public Guid DestinationId { get; private set; }

    private TourDestinationLink() { }

    public TourDestinationLink(Guid tourId, Guid destinationId)
    {
        DomainException.ThrowIf(tourId == Guid.Empty, "El tour es obligatorio.");
        DomainException.ThrowIf(destinationId == Guid.Empty, "El destino es obligatorio.");

        TourId = tourId;
        DestinationId = destinationId;
    }
}
