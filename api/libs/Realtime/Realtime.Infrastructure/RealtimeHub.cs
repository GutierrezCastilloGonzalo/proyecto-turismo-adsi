using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Realtime.Abstractions;

namespace Realtime.Infrastructure;

/// <summary>
/// Central SignalR hub for the Colver realtime pipeline. Two well-known client
/// methods are delivered to connected clients:
///
/// <list type="bullet">
///   <item><c>invalidate</c> — cache invalidation, consumed by <c>useRealtimeInvalidation</c>
///     in the frontend. Payload: <c>InvalidatePayload</c>.</item>
///   <item><c>notify</c> — targeted notification, consumed by <c>useRealtimeNotifications</c>
///     in the frontend. Payload: <c>NotifyPayload</c>.</item>
/// </list>
///
/// <para>
/// On connect, each client is added to the following SignalR groups based on
/// its auth claims and the <c>?branch=</c> query string from the handshake:
/// </para>
///
/// <list type="bullet">
///   <item><c>"all"</c> — every connected user (broadcast channel).</item>
///   <item><c>"user:{userId}"</c> — the user's own channel (one per user, multi-tab aware).</item>
///   <item><c>"branch:{branchId}"</c> — the user's currently active branch. Changes
///     at runtime via the <see cref="SwitchBranch"/> hub method without reconnecting.</item>
///   <item><c>"role:{role}"</c> — one per role claim the user has.</item>
/// </list>
///
/// <para>
/// The <see cref="IUserConnectionTracker"/> maintains a user → connection IDs map
/// used by the audience resolver at the Messaging layer to implement
/// <c>Audience.Except(...)</c> via server-side filtering.
/// </para>
/// </summary>
[Authorize]
public class RealtimeHub(IUserConnectionTracker tracker) : Hub
{
    public const string GroupAll = "all";
    public const string UserGroupPrefix = "user:";
    public const string BranchGroupPrefix = "branch:";
    public const string RoleGroupPrefix = "role:";

    public override async Task OnConnectedAsync()
    {
        if (!TryGetUserId(out var userId))
        {
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupAll);
        await Groups.AddToGroupAsync(Context.ConnectionId, $"{UserGroupPrefix}{userId}");

        var http = Context.GetHttpContext();
        var branchId = http?.Request.Query["branch"].ToString();
        if (!string.IsNullOrEmpty(branchId))
            await Groups.AddToGroupAsync(Context.ConnectionId, $"{BranchGroupPrefix}{branchId}");

        foreach (var role in Context.User!.FindAll(ClaimTypes.Role))
            await Groups.AddToGroupAsync(Context.ConnectionId, $"{RoleGroupPrefix}{role.Value}");

        tracker.Register(userId, Context.ConnectionId);

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (TryGetUserId(out var userId))
            tracker.Unregister(userId, Context.ConnectionId);

        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Invoked by the client when the active branch changes. Re-arms group
    /// membership without reconnecting. Called from the frontend as
    /// <c>connection.invoke("SwitchBranch", oldBranchId, newBranchId)</c>.
    /// </summary>
    public async Task SwitchBranch(string? oldBranchId, string? newBranchId)
    {
        if (!string.IsNullOrEmpty(oldBranchId))
            await Groups.RemoveFromGroupAsync(
                Context.ConnectionId,
                $"{BranchGroupPrefix}{oldBranchId}"
            );
        if (!string.IsNullOrEmpty(newBranchId))
            await Groups.AddToGroupAsync(Context.ConnectionId, $"{BranchGroupPrefix}{newBranchId}");
    }

    private bool TryGetUserId(out Guid userId)
    {
        userId = Guid.Empty;
        var raw = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        return !string.IsNullOrEmpty(raw) && Guid.TryParse(raw, out userId);
    }
}
