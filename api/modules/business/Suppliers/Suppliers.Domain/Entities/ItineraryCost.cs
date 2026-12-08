using Catalog.Domain.Entities;
using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Suppliers.Domain.Entities;

/// <summary>
/// Plantilla de costo teórico de un día de itinerario: cuánto cuesta ESTIMADAMENTE operar un
/// servicio ese día. Cuando se confirma una venta, estas filas se clonan a
/// operations.booking_services (molde vs. ejecución real).
///
/// La fila describe la COMPRA al proveedor: <see cref="BillingUnit"/> (cómo cobra: por
/// persona, lote cerrado, habitación-noche, noche flat, vehículo-tramo o gratis) × <see
/// cref="Quantity"/> × <see cref="UnitPrice"/> = <see cref="LineTotal"/> (lo pagado). El
/// prorrateo entre pasajeros es una fórmula (<see cref="PerPaxShare"/>), no un dato: por eso
/// no hay bifurcación por tipo en los consumidores.
/// </summary>
public sealed class ItineraryCost : AggregateRoot
{
    /// <summary>Unidades comerciales: cómo cobra el proveedor. FREE no factura.</summary>
    public static class BillingUnits
    {
        public const string PerPerson = "PER_PERSON";
        public const string PerLot = "PER_LOT";
        public const string PerRoomNight = "PER_ROOM_NIGHT";
        public const string PerNightFlat = "PER_NIGHT_FLAT";
        public const string PerVehicleTrip = "PER_VEHICLE_TRIP";
        public const string Free = "FREE";
    }

    private static readonly string[] ValidBillingUnits =
    [
        BillingUnits.PerPerson,
        BillingUnits.PerLot,
        BillingUnits.PerRoomNight,
        BillingUnits.PerNightFlat,
        BillingUnits.PerVehicleTrip,
        BillingUnits.Free,
    ];

    public Guid ItineraryId { get; private set; }
    public Catalog.Domain.Entities.Itinerary Itinerary { get; private set; } = null!;
    public Guid ServiceId { get; private set; }
    public Catalog.Domain.Entities.Service Service { get; private set; } = null!;
    public Guid? SupplierId { get; private set; }
    public Supplier? Supplier { get; private set; }
    public string BillingUnit { get; private set; } = null!;

    /// <summary>Cuántas unidades se consumen (personas, lotes, hab-noche, noches, tramos).</summary>
    public decimal Quantity { get; private set; }

    /// <summary>Precio de UNA unidad en su moneda. Null sólo en FREE.</summary>
    public decimal? UnitPrice { get; private set; }
    public Guid? CurrencyId { get; private set; }
    public Currency? Currency { get; private set; }

    /// <summary>Lo pagado al proveedor: Quantity × UnitPrice (0 si FREE). No mapeado.</summary>
    public decimal LineTotal =>
        BillingUnit == BillingUnits.Free ? 0m : Quantity * (UnitPrice ?? 0m);

    /// <summary>Lo que aporta al precio por pasajero: LineTotal ÷ pax.</summary>
    public decimal PerPaxShare(int pax)
    {
        DomainException.ThrowIf(pax <= 0, "Los pasajeros deben ser mayores a 0.");
        return Math.Round(LineTotal / pax, 2);
    }

    private ItineraryCost() { }

    public ItineraryCost(
        Guid itineraryId,
        Guid serviceId,
        Guid? supplierId,
        string billingUnit,
        decimal quantity,
        decimal? unitPrice,
        Guid? currencyId
    )
    {
        DomainException.ThrowIf(itineraryId == Guid.Empty, "El itinerario es obligatorio.");
        DomainException.ThrowIf(serviceId == Guid.Empty, "El servicio es obligatorio.");
        Validate(billingUnit, quantity, unitPrice, currencyId);

        ItineraryId = itineraryId;
        ServiceId = serviceId;
        SupplierId = supplierId == Guid.Empty ? null : supplierId;
        BillingUnit = billingUnit.Trim();
        Quantity = quantity;
        UnitPrice = unitPrice;
        CurrencyId = currencyId;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void Update(
        Guid serviceId,
        Guid? supplierId,
        string billingUnit,
        decimal quantity,
        decimal? unitPrice,
        Guid? currencyId
    )
    {
        DomainException.ThrowIf(serviceId == Guid.Empty, "El servicio es obligatorio.");
        Validate(billingUnit, quantity, unitPrice, currencyId);

        ServiceId = serviceId;
        SupplierId = supplierId == Guid.Empty ? null : supplierId;
        BillingUnit = billingUnit.Trim();
        Quantity = quantity;
        UnitPrice = unitPrice;
        CurrencyId = currencyId;
        TouchUpdatedAt();
    }

    public void Deactivate() => SoftDelete();

    public void Activate() => Restore();

    /// FREE no factura: cantidad 1, sin precio ni moneda. El resto exige cantidad > 0,
    /// precio ≥ 0 y moneda. El total de línea (Quantity × UnitPrice) es lo que se paga al
    /// proveedor y lo que usan tanto la estimación operativa como el prorrateo comercial.
    private static void Validate(
        string billingUnit,
        decimal quantity,
        decimal? unitPrice,
        Guid? currencyId
    )
    {
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(billingUnit),
            "La unidad comercial es obligatoria."
        );
        var normalizedBillingUnit = billingUnit.Trim();
        DomainException.ThrowIf(
            !ValidBillingUnits.Contains(normalizedBillingUnit),
            "La unidad comercial debe ser PER_PERSON, PER_LOT, PER_ROOM_NIGHT, PER_NIGHT_FLAT, PER_VEHICLE_TRIP o FREE."
        );

        if (normalizedBillingUnit == BillingUnits.Free)
        {
            DomainException.ThrowIf(
                unitPrice is not null || currencyId is not null,
                "Un costo gratuito no debe tener precio ni moneda."
            );
            return;
        }

        DomainException.ThrowIf(quantity <= 0, "La cantidad debe ser mayor a 0.");
        DomainException.ThrowIf(
            unitPrice is null,
            "El precio unitario es obligatorio salvo en FREE."
        );
        DomainException.ThrowIf(unitPrice < 0, "El precio unitario no puede ser negativo.");
        DomainException.ThrowIf(
            currencyId is null || currencyId == Guid.Empty,
            "La moneda es obligatoria salvo en FREE."
        );
    }
}
