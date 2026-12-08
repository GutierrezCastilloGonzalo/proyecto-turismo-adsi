using Sales.Domain.Entities;
using Setup.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Purchases.Domain.Entities;

/// <summary>
/// Un costo del itinerario de la venta pedido al proveedor. Es una FOTO tomada al generar la
/// orden: los costos de la venta se borran y se recrean (quitar línea, "volver a la plantilla"),
/// así que la orden no puede depender de leerlos en vivo.
///
/// <para>
/// <see cref="BookingItineraryCostId"/> es el vínculo con el costo mientras la orden está viva:
/// la FK es Restrict (el costo no se puede borrar con una orden encima) y un índice único parcial
/// impide que el mismo costo esté en dos órdenes. Al anular la orden se pone en null y el costo
/// queda libre para comprarse de nuevo; la línea conserva su snapshot.
/// </para>
///
/// <para>
/// <see cref="UnitPrice"/> es lo pactado con el proveedor, que puede diferir del estimado de la
/// venta. FREE no se compra: no hay nada que pedir ni pagar.
/// </para>
/// </summary>
public sealed class PurchaseOrderLine : BaseEntity
{
    public const int ServiceNameMaxLength = 2000;

    private static readonly string[] ValidBillingUnits =
    [
        BookingItineraryCost.BillingUnits.PerPerson,
        BookingItineraryCost.BillingUnits.PerLot,
        BookingItineraryCost.BillingUnits.PerRoomNight,
        BookingItineraryCost.BillingUnits.PerNightFlat,
        BookingItineraryCost.BillingUnits.PerVehicleTrip,
    ];

    public Guid PurchaseOrderId { get; private set; }

    /// <summary>Costo de la venta que originó la línea; null si la orden se anuló.</summary>
    public Guid? BookingItineraryCostId { get; private set; }

    public Guid ServiceId { get; private set; }

    /// <summary>Nombre del servicio en el idioma de la reserva, congelado.</summary>
    public string ServiceName { get; private set; } = null!;

    public int DayNumber { get; private set; }

    /// <summary>Fecha del servicio: fecha de viaje + día − 1. Null si la reserva no tiene fecha.</summary>
    public DateOnly? ServiceDate { get; private set; }

    public string BillingUnit { get; private set; } = null!;
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }

    /// <summary>Lo que se le debe al proveedor por esta línea. No mapeado.</summary>
    public decimal LineTotal => Math.Round(Quantity * UnitPrice, 2, MidpointRounding.AwayFromZero);

    private PurchaseOrderLine() { }

    internal PurchaseOrderLine(
        Guid purchaseOrderId,
        Guid? bookingItineraryCostId,
        Guid serviceId,
        string serviceName,
        int dayNumber,
        DateOnly? serviceDate,
        string billingUnit,
        decimal quantity,
        decimal unitPrice
    )
    {
        DomainException.ThrowIf(purchaseOrderId == Guid.Empty, "La orden es obligatoria.");
        DomainException.ThrowIf(
            bookingItineraryCostId == Guid.Empty,
            "El costo de la venta no puede ser un id vacío."
        );
        DomainException.ThrowIf(serviceId == Guid.Empty, "El servicio es obligatorio.");
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(serviceName),
            "El nombre del servicio es obligatorio."
        );
        DomainException.ThrowIf(
            serviceName.Trim().Length > ServiceNameMaxLength,
            $"El nombre del servicio no puede superar {ServiceNameMaxLength} caracteres."
        );
        DomainException.ThrowIf(dayNumber <= 0, "El número de día debe ser mayor a cero.");
        DomainException.ThrowIf(
            string.IsNullOrWhiteSpace(billingUnit)
                || !ValidBillingUnits.Contains(billingUnit.Trim()),
            "La unidad comercial debe ser PER_PERSON, PER_LOT, PER_ROOM_NIGHT, PER_NIGHT_FLAT o PER_VEHICLE_TRIP. Un costo gratuito no se compra."
        );
        ValidateAmounts(quantity, unitPrice);

        PurchaseOrderId = purchaseOrderId;
        BookingItineraryCostId = bookingItineraryCostId;
        ServiceId = serviceId;
        ServiceName = serviceName.Trim();
        DayNumber = dayNumber;
        ServiceDate = serviceDate;
        BillingUnit = billingUnit.Trim();
        Quantity = quantity;
        UnitPrice = unitPrice;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    internal void Update(decimal quantity, decimal unitPrice)
    {
        ValidateAmounts(quantity, unitPrice);
        Quantity = quantity;
        UnitPrice = unitPrice;
        TouchUpdatedAt();
    }

    /// <summary>La orden se anuló: el costo de la venta queda libre para otra orden.</summary>
    internal void DetachCost()
    {
        if (BookingItineraryCostId is null)
            return;
        BookingItineraryCostId = null;
        TouchUpdatedAt();
    }

    private static void ValidateAmounts(decimal quantity, decimal unitPrice)
    {
        DomainException.ThrowIf(quantity <= 0, "La cantidad debe ser mayor a 0.");
        DomainException.ThrowIf(unitPrice < 0, "El precio unitario no puede ser negativo.");
        // Las columnas son numeric(12,2): más decimales se redondearían al guardar y el total
        // persistido dejaría de coincidir con la suma de las líneas.
        DomainException.ThrowIf(
            decimal.Round(quantity, 2) != quantity || decimal.Round(unitPrice, 2) != unitPrice,
            "Cantidad y precio admiten como máximo 2 decimales."
        );
    }
}
