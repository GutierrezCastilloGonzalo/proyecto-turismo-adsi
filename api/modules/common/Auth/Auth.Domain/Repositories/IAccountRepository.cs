using Auth.Domain.Entities;
using Setup.Domain.Repositories;

namespace Auth.Domain.Repositories;

public interface IAccountRepository : IRepository<Account>
{
    Task<Account?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Account?> FindByEmailAsync(string email, CancellationToken ct = default);
    Task<Account?> FindByIdWithSessionsAsync(Guid id, CancellationToken ct = default);
    Task<Account?> FindActiveByPersonIdAsync(Guid personId, CancellationToken ct = default);
}
