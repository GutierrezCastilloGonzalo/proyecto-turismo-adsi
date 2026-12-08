using Catalog.Domain.Entities;
using Setup.Domain.Repositories;

namespace Catalog.Domain.Repositories;

public interface ICurrencyRepository : IEntityRepository<Currency>
{
    Task<Currency?> GetByCodeAsync(string code, CancellationToken ct = default);
    Task<bool> ExistsByCodeAsync(string code, CancellationToken ct = default);

    /// <summary>Todas las monedas, activas o no — usado por el diff del sync ISO 4217.</summary>
    Task<List<Currency>> FindAllUnfilteredAsync(CancellationToken ct = default);
}
