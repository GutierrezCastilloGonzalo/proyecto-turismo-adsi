namespace Messaging.Abstractions;

/// <summary>
/// Composable audience algebra for targeting notification recipients.
/// The <c>IAudienceResolver</c> in Messaging.Infrastructure translates these
/// into SignalR group names + excluded connection IDs.
/// </summary>
public abstract record Audience
{
    /// <summary>The actor who triggered the event (current user).</summary>
    public sealed record Self : Audience;

    /// <summary>All connected users (SignalR group "all").</summary>
    public sealed record AllUsers : Audience;

    /// <summary>A specific user by their account ID.</summary>
    public sealed record SpecificUser(Guid UserId) : Audience;

    /// <summary>All users with a given role code.</summary>
    public sealed record Role(string RoleCode) : Audience;

    /// <summary>All users connected to a specific branch.</summary>
    public sealed record Branch(Guid BranchId) : Audience;

    /// <summary>All users belonging to an organization.</summary>
    public sealed record Organization(Guid OrgId) : Audience;

    /// <summary>
    /// Subtraction: <paramref name="Base"/> minus <paramref name="Excluded"/>.
    /// Typical usage: <c>new Except(new Branch(x), new Self())</c> — "everyone
    /// in branch X except the actor".
    /// </summary>
    public sealed record Except(Audience Base, Audience Excluded) : Audience;

    /// <summary>Union of multiple audiences.</summary>
    public sealed record Union(params Audience[] Audiences) : Audience;

    /// <summary>
    /// All users that can act on (<paramref name="Resource"/>, <paramref name="Action"/>)
    /// within <paramref name="BranchId"/>. Resolved at dispatch time via Auth
    /// (<c>IUsersByPermissionResolver</c>). Útil para audiencias del tipo "los que
    /// pueden gestionar TOECE en esta sede" sin enumerar usuarios uno a uno.
    /// </summary>
    public sealed record Permission(Guid BranchId, string Resource, string Action) : Audience;
}
