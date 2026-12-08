using Auth.Domain.Entities;
using Auth.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Auth.Infrastructure.Repositories;

public sealed class UserPermissionRepository(DbContext db) : IUserPermissionRepository
{
    public async Task<IReadOnlySet<string>> GetPermissionKeysAsync(
        Guid accountId,
        CancellationToken ct = default
    )
    {
        var roleIds = await db.Set<AccountRole>()
            .Where(ar => ar.AccountId == accountId)
            .Select(ar => ar.RoleId)
            .ToListAsync(ct);

        if (roleIds.Count == 0)
            return new HashSet<string>(StringComparer.Ordinal);

        var roles = await db.Set<AppRole>()
            .Where(r => roleIds.Contains(r.Id) && r.IsActive)
            .Include(r => r.Permissions)
            .ToListAsync(ct);

        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var role in roles)
        {
            if (role.Name == AppRole.AdminRoleName)
                keys.Add(AppRole.AdminWildcardKey);

            foreach (var perm in role.Permissions)
                keys.Add(perm.Key);
        }

        return keys;
    }

    public async Task<IReadOnlyList<string>> GetRoleNamesAsync(
        Guid accountId,
        CancellationToken ct = default
    )
    {
        var roleIds = await db.Set<AccountRole>()
            .Where(ar => ar.AccountId == accountId)
            .Select(ar => ar.RoleId)
            .ToListAsync(ct);

        if (roleIds.Count == 0)
            return Array.Empty<string>();

        return await db.Set<AppRole>()
            .Where(r => roleIds.Contains(r.Id) && r.IsActive)
            .Select(r => r.Name)
            .ToListAsync(ct);
    }
}
