using Pricing.Domain.Entities;
using Setup.Domain.Repositories;

namespace Pricing.Domain.Repositories;

public interface ITourTariffRepository : IEntityRepository<TourTariff>
{
    /// <summary>Trae la moneda cargada: todo el cálculo de precio se expresa en ella.</summary>
    Task<TourTariff?> GetByTourIdAsync(Guid tourId, CancellationToken ct = default);
}
