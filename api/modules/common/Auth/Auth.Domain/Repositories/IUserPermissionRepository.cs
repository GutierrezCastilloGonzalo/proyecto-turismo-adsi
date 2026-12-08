namespace Auth.Domain.Repositories;

public interface IUserPermissionRepository
{
    Task<IReadOnlySet<string>> GetPermissionKeysAsync(
        Guid accountId,
        CancellationToken ct = default
    );
    Task<IReadOnlyList<string>> GetRoleNamesAsync(Guid accountId, CancellationToken ct = default);
}
