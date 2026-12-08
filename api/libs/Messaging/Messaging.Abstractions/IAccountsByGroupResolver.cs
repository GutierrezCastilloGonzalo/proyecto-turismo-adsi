namespace Messaging.Abstractions;

/// <summary>
/// Expands SignalR group names (e.g., "branch:{id}", "role:{code}", "all")
/// into concrete account IDs. Used by the Persistent and Push channel strategies
/// to create per-user records for audience types beyond "user:{id}".
/// </summary>
public interface IAccountsByGroupResolver
{
    Task<IReadOnlyList<Guid>> ResolveAccountIdsAsync(
        IReadOnlyCollection<string> groups,
        CancellationToken ct = default
    );
}
