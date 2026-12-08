namespace Realtime.Abstractions;

/// <summary>
/// Per-user connection tracker. Maintains the set of active SignalR connection IDs
/// for each authenticated user, so the audience resolver can implement
/// <c>Audience.Except(group, Self)</c> via <c>GroupExcept(group, excludedConnectionIds)</c>
/// at the server side — never sending bytes to the actor's own connections.
///
/// <para>
/// The hub registers/unregisters connections in <c>OnConnectedAsync</c> and
/// <c>OnDisconnectedAsync</c>. The broadcaster reads the connection list when
/// resolving <c>Except</c> clauses.
/// </para>
///
/// <para>
/// <b>Scale-out note:</b> the default implementation is in-memory and works for a
/// single backend instance. When scaling to multiple instances, replace with a
/// Redis-backed implementation — see <c>docs/ROADMAP.md</c> section on scale-out.
/// </para>
/// </summary>
public interface IUserConnectionTracker
{
    /// <summary>Records that the given connection belongs to the user.</summary>
    void Register(Guid userId, string connectionId);

    /// <summary>Removes the connection from the user's active set.</summary>
    void Unregister(Guid userId, string connectionId);

    /// <summary>
    /// Returns a snapshot of the user's current connection IDs. Empty if the
    /// user has no active connections.
    /// </summary>
    IReadOnlyCollection<string> GetConnectionsFor(Guid userId);
}
