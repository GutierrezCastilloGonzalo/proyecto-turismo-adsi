using Catalog.Domain.Entities;
using Setup.Domain.Repositories;

namespace Catalog.Domain.Repositories;

public interface ILanguageRepository : IEntityRepository<Language>
{
    Task<Language?> GetByCodeAsync(string code, CancellationToken ct = default);

    /// <summary>
    /// Busca el código sin filtrar por IsActive, porque el índice único de Code tampoco filtra.
    /// Filtrar acá dejaría pasar la validación y reventaría después con un 23505 de Postgres.
    /// </summary>
    Task<bool> ExistsByCodeAsync(string code, CancellationToken ct = default);

    Task<Language?> GetDefaultAsync(CancellationToken ct = default);
}
