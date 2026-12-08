namespace Auth.Application.Services;

public interface IPermissionCache
{
    Task<IReadOnlySet<string>?> GetUserPermissionsAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    );

    Task SetUserPermissionsAsync(
        Guid userId,
        IEnumerable<string> permissionKeys,
        CancellationToken cancellationToken = default
    );

    Task InvalidateUserPermissionsAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlySet<string>?> GetRolePermissionsAsync(
        Guid roleId,
        CancellationToken cancellationToken = default
    );

    Task SetRolePermissionsAsync(
        Guid roleId,
        IEnumerable<string> permissionKeys,
        CancellationToken cancellationToken = default
    );

    Task InvalidateRolePermissionsAsync(Guid roleId, CancellationToken cancellationToken = default);
}
