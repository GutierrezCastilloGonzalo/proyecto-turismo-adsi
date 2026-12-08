using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Sales.Domain.Entities;

/// <summary>
/// Costo de un día del paquete: copia de <c>suppliers.itinerary_costs</c> al agregar la línea,
/// editable en cotización. Es el presupuesto operativo de ESTA venta; al confirmar, Operaciones
/// lo convierte en la tarea de compra real.
///
/// Igual que la plantilla, describe la COMPRA: <see cref="BillingUnit"/> × <see
/// cref="Quantity"/> × <see cref="UnitPrice"/> = <see cref="LineTotal"/>. Al clonar, la
/// cantidad de PER_PERSON se setea a los pax de la línea; el prorrateo es la fórmula <see
/// cref="PerPaxShare"/>. Misma regla que la plantilla: FREE no lleva precio ni moneda; el
/// resto exige cantidad, precio y moneda.
/// </summary>
public sealed class BookingItineraryCost : AggregateRoot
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

    public Guid BookingItineraryId { get; private set; }
    public BookingItinerary BookingItinerary { get; private set; } = null!;
    public Guid ServiceId { get; private set; }
    public Catalog.Domain.Entities.Service Service { get; private set; } = null!;
    public Guid? SupplierId { get; private set; }
    public Suppliers.Domain.Entities.Supplier? Supplier { get; private set; }
    public string BillingUnit { get; private set; } = null!;

    /// <summary>Cuántas unidades se consumen (personas, lotes, hab-noche, noches, tramos).</summary>
    public decimal Quantity { get; private set; }

    /// <summary>Precio de UNA unidad en su moneda. Null sólo en FREE.</summary>
    public decimal? UnitPrice { get; private set; }
    public Guid? CurrencyId { get; private set; }
    public Catalog.Domain.Entities.Currency? Currency { get; private set; }

    /// <summary>Lo pagado al proveedor: Quantity × UnitPrice (0 si FREE). No mapeado.</summary>
    public decimal LineTotal =>
        BillingUnit == BillingUnits.Free ? 0m : Quantity * (UnitPrice ?? 0m);

    /// <summary>Lo que aporta al precio por pasajero: LineTotal ÷ pax.</summary>
    public decimal PerPaxShare(int pax)
    {
        DomainException.ThrowIf(pax <= 0, "Los pasajeros deben ser mayores a 0.");
        return Math.Round(LineTotal / pax, 2);
    }

    /// <summary>De qué costo de plantilla salió; sin FK, sólo trazabilidad.</summary>
    public Guid? SourceItineraryCostId { get; private set; }

    private BookingItineraryCost() { }

    public BookingItineraryCost(
        Guid bookingItineraryId,
        Guid serviceId,
        Guid? supplierId,
        string billingUnit,
        decimal quantity,
        decimal? unitPrice,
        Guid? currencyId,
        Guid? sourceItineraryCostId = null
    )
    {
        DomainException.ThrowIf(bookingItineraryId == Guid.Empty, "El día es obligatorio.");
        DomainException.ThrowIf(serviceId == Guid.Empty, "El servicio es obligatorio.");
        Validate(billingUnit, quantity, unitPrice, currencyId);

        BookingItineraryId = bookingItineraryId;
        ServiceId = serviceId;
        SupplierId = supplierId == Guid.Empty ? null : supplierId;
        BillingUnit = billingUnit.Trim();
        Quantity = quantity;
        UnitPrice = unitPrice;
        CurrencyId = currencyId;
        SourceItineraryCostId = sourceItineraryCostId == Guid.Empty ? null : sourceItineraryCostId;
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

    /// <summary>Actualiza la cantidad de un costo PER_PERSON al cambiar los pax totales del tour.</summary>
    public void SyncPerPersonQuantity(int pax)
    {
        DomainException.ThrowIf(pax <= 0, "Los pasajeros deben ser mayores a 0.");
        if (BillingUnit != BillingUnits.PerPerson || Quantity == pax)
            return;
        Quantity = pax;
        TouchUpdatedAt();
    }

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
        var normalized = billingUnit.Trim();
        DomainException.ThrowIf(
            !ValidBillingUnits.Contains(normalized),
            "La unidad comercial debe ser PER_PERSON, PER_LOT, PER_ROOM_NIGHT, PER_NIGHT_FLAT, PER_VEHICLE_TRIP o FREE."
        );

        if (normalized == BillingUnits.Free)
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
