using Catalog.Domain.Entities;
using Setup.Domain.Exceptions;

namespace Suppliers.Domain.Entities;

/// <summary>
/// Tarifario de compra: un costo neto por par proveedor + servicio.
/// PK compuesta; no hay Guid ni soft-delete.
/// </summary>
public sealed class SupplierService
{
    public Guid SupplierId { get; private set; }
    public Supplier Supplier { get; private set; } = null!;
    public Guid ServiceId { get; private set; }
    public Catalog.Domain.Entities.Service Service { get; private set; } = null!;
    public decimal NetCost { get; private set; }
    public Guid CurrencyId { get; private set; }
    public Currency Currency { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private SupplierService() { }

    public SupplierService(Guid supplierId, Guid serviceId, decimal netCost, Guid currencyId)
    {
        DomainException.ThrowIf(supplierId == Guid.Empty, "El proveedor es obligatorio.");
        DomainException.ThrowIf(serviceId == Guid.Empty, "El servicio es obligatorio.");
        ValidateMoney(netCost, currencyId);

        SupplierId = supplierId;
        ServiceId = serviceId;
        NetCost = netCost;
        CurrencyId = currencyId;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Update(decimal netCost, Guid currencyId)
    {
        ValidateMoney(netCost, currencyId);
        NetCost = netCost;
        CurrencyId = currencyId;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    private static void ValidateMoney(decimal netCost, Guid currencyId)
    {
        DomainException.ThrowIf(netCost < 0, "El costo neto no puede ser negativo.");
        DomainException.ThrowIf(currencyId == Guid.Empty, "La moneda es obligatoria.");
    }
}
