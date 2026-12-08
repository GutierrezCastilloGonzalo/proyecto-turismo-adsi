using Setup.Domain.Repositories;
using Suppliers.Domain.Entities;

namespace Suppliers.Domain.Repositories;

public interface ISupplierServiceRepository : IRepository<SupplierService>
{
    Task<SupplierService?> FindAsync(
        Guid supplierId,
        Guid serviceId,
        CancellationToken ct = default
    );

    Task<IReadOnlyList<SupplierService>> ListBySupplierIdAsync(
        Guid supplierId,
        CancellationToken ct = default
    );

    Task<IReadOnlyList<SupplierService>> ListByServiceIdAsync(
        Guid serviceId,
        CancellationToken ct = default
    );

    /// <summary>
    /// Ids de servicio que al menos un proveedor ya factura. Usado para filtrar el picker de
    /// servicio al cargar un costo de itinerario: solo tiene sentido ofrecer los que ya tienen
    /// tarifa de compra.
    /// </summary>
    Task<IReadOnlyList<Guid>> ListDistinctServiceIdsAsync(CancellationToken ct = default);
}
