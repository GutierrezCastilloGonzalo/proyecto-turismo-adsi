using Auth.Domain.Repositories;
using Messaging.Abstractions;

namespace Auth.Infrastructure.Services;

public sealed class AccountsByGroupResolver(IUsersByPermissionResolver usersByPermissionResolver)
    : IAccountsByGroupResolver
{
    public async Task<IReadOnlyList<Guid>> ResolveAccountIdsAsync(
        IReadOnlyCollection<string> groups,
        CancellationToken ct = default
    )
    {
        var result = new HashSet<Guid>();

        foreach (var group in groups)
        {
            if (group.StartsWith("user:") && Guid.TryParse(group[5..], out var accountId))
            {
                result.Add(accountId);
            }
            else if (group.StartsWith("perm:"))
            {
                var parts = group[5..].Split(':');
                if (parts.Length == 2)
                {
                    var ids = await usersByPermissionResolver.ResolveAsync(
                        parts[0],
                        parts[1],
                        branchId: null,
                        ct
                    );
                    foreach (var id in ids)
                        result.Add(id);
                }
            }
        }

        return result.ToList();
    }
}
