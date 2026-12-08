using Auth.Domain.Entities;
using Auth.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Setup.Infrastructure.Persistence;

namespace Auth.Infrastructure.Repositories;

public sealed class AccountRepository(DbContext context)
    : Repository<Account>(context),
        IAccountRepository
{
    public Task<Account?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Context.Set<Account>().FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<Account?> FindByEmailAsync(string email, CancellationToken ct = default)
    {
        var trimmed = email.Trim().ToLowerInvariant();
        return Context.Set<Account>().FirstOrDefaultAsync(a => a.Email == trimmed, ct);
    }

    public Task<Account?> FindByIdWithSessionsAsync(Guid id, CancellationToken ct = default) =>
        Context.Set<Account>().Include(a => a.Sessions).FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<Account?> FindActiveByPersonIdAsync(
        Guid personId,
        CancellationToken ct = default
    ) => Context.Set<Account>().FirstOrDefaultAsync(a => a.PersonId == personId && a.IsActive, ct);
}
