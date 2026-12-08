namespace Auth.Domain.Repositories;

public interface IUsersByPermissionResolver
{
    Task<IReadOnlyList<Guid>> ResolveAsync(
        string resource,
        string action,
        Guid? branchId = null,
        CancellationToken cancellationToken = default
    );
}
