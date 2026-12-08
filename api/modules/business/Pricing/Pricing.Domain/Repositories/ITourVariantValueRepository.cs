using Pricing.Domain.Entities;
using Setup.Domain.Repositories;

namespace Pricing.Domain.Repositories;

public interface ITourVariantValueRepository : IEntityRepository<TourVariantValue>
{
    Task<IReadOnlyList<TourVariantValue>> ListByVariantAsync(
        Guid tourVariantId,
        CancellationToken ct = default
    );

    /// <summary>Carga los valores de varias variantes de una sola vez, para no hacer N+1 al listar.</summary>
    Task<IReadOnlyList<TourVariantValue>> ListByVariantsAsync(
        IReadOnlyCollection<Guid> tourVariantIds,
        CancellationToken ct = default
    );
}
