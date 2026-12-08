using Auth.Application.Services;

namespace Auth.Infrastructure.Services;

public sealed class NullPermissionCache : IPermissionCache
{
    public Task<IReadOnlySet<string>?> GetUserPermissionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    ) => Task.FromResult<IReadOnlySet<string>?>(null);

    public Task SetUserPermissionsAsync(
        Guid userId,
        IEnumerable<string> permissionKeys,
        CancellationToken cancellationToken = default
    ) => Task.CompletedTask;

    public Task InvalidateUserPermissionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    ) => Task.CompletedTask;

    public Task<IReadOnlySet<string>?> GetRolePermissionsAsync(
        Guid roleId,
        CancellationToken cancellationToken = default
    ) => Task.FromResult<IReadOnlySet<string>?>(null);

    public Task SetRolePermissionsAsync(
        Guid roleId,
        IEnumerable<string> permissionKeys,
        CancellationToken cancellationToken = default
    ) => Task.CompletedTask;

    public Task InvalidateRolePermissionsAsync(
        Guid roleId,
        CancellationToken cancellationToken = default
    ) => Task.CompletedTask;
}
