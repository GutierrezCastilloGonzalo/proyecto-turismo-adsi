using Auth.Domain.Entities;
using Auth.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Setup.Infrastructure.Persistence;

namespace Auth.Infrastructure.Repositories;

public sealed class RoleRepository(DbContext context)
    : Repository<AppRole>(context),
        IRoleRepository
{
    public Task<AppRole?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Context.Set<AppRole>().FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<AppRole?> FindByNameAsync(string name, CancellationToken ct = default)
    {
        var trimmed = name.Trim();
        return Context
            .Set<AppRole>()
            .Include(r => r.Permissions)
            .FirstOrDefaultAsync(r => r.Name == trimmed, ct);
    }

    public Task<AppRole?> FindByIdWithPermissionsAsync(Guid id, CancellationToken ct = default) =>
        Context.Set<AppRole>().Include(r => r.Permissions).FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<IReadOnlyList<AppRole>> ListActiveWithPermissionsAsync(
        CancellationToken ct = default
    )
    {
        return await Context
            .Set<AppRole>()
            .Include(r => r.Permissions)
            .Where(r => r.IsActive)
            .OrderBy(r => r.Name)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<AppRole>> ListAllWithPermissionsAsync(
        CancellationToken ct = default
    )
    {
        return await Context
            .Set<AppRole>()
            .Include(r => r.Permissions)
            .OrderBy(r => r.Name)
            .ToListAsync(ct);
    }

    public async Task<bool> HasAccountsAssignedAsync(Guid roleId, CancellationToken ct = default)
    {
        return await Context.Set<AccountRole>().AnyAsync(ar => ar.RoleId == roleId, ct);
    }
}
