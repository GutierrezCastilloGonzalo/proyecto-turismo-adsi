using Auth.Domain.Entities;
using Setup.Domain.Repositories;

namespace Auth.Domain.Repositories;

public interface IRoleRepository : IRepository<AppRole>
{
    Task<AppRole?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<AppRole?> FindByNameAsync(string name, CancellationToken ct = default);
    Task<AppRole?> FindByIdWithPermissionsAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<AppRole>> ListActiveWithPermissionsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<AppRole>> ListAllWithPermissionsAsync(CancellationToken ct = default);
    Task<bool> HasAccountsAssignedAsync(Guid roleId, CancellationToken ct = default);
}
