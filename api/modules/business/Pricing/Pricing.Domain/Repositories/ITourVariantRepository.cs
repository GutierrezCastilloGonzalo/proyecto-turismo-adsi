using Pricing.Domain.Entities;
using Setup.Domain.Repositories;

namespace Pricing.Domain.Repositories;

public interface ITourVariantRepository : IEntityRepository<TourVariant>
{
    /// <summary>
    /// Mitad de lectura del get-or-create dinámico: si la combinación ya se cotizó antes, se
    /// reutiliza esa variante en vez de crear una nueva.
    /// </summary>
    Task<TourVariant?> FindBySignatureAsync(
        Guid tourId,
        string combinationSignature,
        CancellationToken ct = default
    );

    Task<IReadOnlyList<TourVariant>> ListByTourAsync(Guid tourId, CancellationToken ct = default);
}
