using Pricing.Domain.Entities;
using Setup.Domain.Repositories;

namespace Pricing.Domain.Repositories;

public interface IVariantPriceTierRepository : IEntityRepository<VariantPriceTier>
{
    /// <summary>Tramo activo que cubre ese número de pasajeros, si existe.</summary>
    Task<VariantPriceTier?> FindCoveringAsync(
        Guid tourVariantId,
        int paxCount,
        CancellationToken ct = default
    );

    Task<IReadOnlyList<VariantPriceTier>> ListByVariantAsync(
        Guid tourVariantId,
        CancellationToken ct = default
    );

    /// <summary>Tramos de varias variantes de una sola vez, para no hacer N+1 al listar.</summary>
    Task<IReadOnlyList<VariantPriceTier>> ListByVariantsAsync(
        IReadOnlyCollection<Guid> tourVariantIds,
        CancellationToken ct = default
    );

    /// <summary>
    /// True si otro tramo activo de la misma variante ya cubre parte de [minPax, maxPax]. Dos
    /// tramos solapados harían que el precio de un grupo dependa de cuál lea primero la consulta,
    /// que es exactamente el desempate ambiguo que tenía el modelo anterior de tarifas.
    /// </summary>
    Task<bool> ExistsOverlappingAsync(
        Guid tourVariantId,
        int minPax,
        int maxPax,
        Guid? excludeTierId = null,
        CancellationToken ct = default
    );
}
