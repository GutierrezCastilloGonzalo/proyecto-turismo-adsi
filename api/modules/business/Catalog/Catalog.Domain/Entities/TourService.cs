using Setup.Domain.Exceptions;

namespace Catalog.Domain.Entities;

/// <summary>
/// Vínculo entre un tour y un servicio, con el flag que distingue una inclusión de una exclusión,
/// el orden de presentación y si el asesor puede retirarlo en venta con recálculo.
///
/// Clave compuesta (TourId, ServiceId): no hereda de BaseEntity, así que no tiene Id, ni IsActive,
/// ni timestamps. Es la misma forma que Auth.Domain.Entities.AccountRole.
/// El nombre del servicio no vive acá: está en i18n.entity_translations colgando de Service.
/// </summary>
public sealed class TourService
{
    public Guid TourId { get; private set; }
    public Guid ServiceId { get; private set; }
    public bool IsIncluded { get; private set; }

    /// <summary>Orden de presentación de los incluidos/excluidos. Default 0 (orden de carga).</summary>
    public int SortOrder { get; private set; }

    /// <summary>El asesor puede retirarlo en venta (con recálculo). Default false.</summary>
    public bool IsOptional { get; private set; }

    private TourService() { }

    public TourService(
        Guid tourId,
        Guid serviceId,
        bool isIncluded,
        int sortOrder = 0,
        bool isOptional = false
    )
    {
        DomainException.ThrowIf(tourId == Guid.Empty, "El tour es obligatorio.");
        DomainException.ThrowIf(serviceId == Guid.Empty, "El servicio es obligatorio.");
        DomainException.ThrowIf(sortOrder < 0, "El orden no puede ser negativo.");

        TourId = tourId;
        ServiceId = serviceId;
        IsIncluded = isIncluded;
        SortOrder = sortOrder;
        IsOptional = isOptional;
    }

    /// <summary>
    /// Ajusta el vínculo sin recrear la fila. Lo usa el reemplazo del conjunto para los vínculos
    /// que ya existían: así se evita un DELETE + INSERT por cada fila que no cambió.
    /// </summary>
    public void SetIncluded(bool isIncluded, int sortOrder, bool isOptional)
    {
        DomainException.ThrowIf(sortOrder < 0, "El orden no puede ser negativo.");
        IsIncluded = isIncluded;
        SortOrder = sortOrder;
        IsOptional = isOptional;
    }
}
