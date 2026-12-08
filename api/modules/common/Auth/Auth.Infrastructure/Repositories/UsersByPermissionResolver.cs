using Auth.Domain.Entities;
using Auth.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Setup.Application.Common;

namespace Auth.Infrastructure.Repositories;

public sealed class UsersByPermissionResolver(IUnitOfWork uow) : IUsersByPermissionResolver
{
    public async Task<IReadOnlyList<Guid>> ResolveAsync(
        string resource,
        string action,
        Guid? branchId = null,
        CancellationToken cancellationToken = default
    )
    {
        var superadminRole = await uow.Query<AppRole>()
            .Where(r => r.IsActive && r.Name == AppRole.AdminRoleName)
            .Select(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var matchingRoleIds = await uow.Query<RolePermission>()
            .Where(rp =>
                (rp.Resource == resource && rp.Action == action)
                || (rp.Resource == "*" && rp.Action == "*")
            )
            .Select(rp => rp.RoleId)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (superadminRole != Guid.Empty && !matchingRoleIds.Contains(superadminRole))
        {
            matchingRoleIds.Add(superadminRole);
        }

        if (matchingRoleIds.Count == 0)
            return [];

        var accountIds = await uow.Query<AccountRole>()
            .Where(ar => matchingRoleIds.Contains(ar.RoleId))
            .Join(
                uow.Query<Account>().Where(a => a.IsActive),
                ar => ar.AccountId,
                a => a.Id,
                (ar, a) => ar.AccountId
            )
            .Distinct()
            .ToListAsync(cancellationToken);

        return accountIds;
    }
}
